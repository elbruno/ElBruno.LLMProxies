using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Analytics.Api.Persistence;

namespace Analytics.Api.Usage;

public interface IUsagePricingRefreshService
{
    Task<UsagePricingRefreshResult> RefreshFromAzureRetailAsync(
        string updatedBy,
        string sourceReference,
        CancellationToken cancellationToken);
}

public sealed record UsagePricingRefreshResult(
    int ChangedRows,
    int ParsedRows,
    int SkippedRows);

public sealed partial class UsagePricingRefreshService(
    IHttpClientFactory httpClientFactory,
    IUsagePricingCatalogStore pricingCatalogStore) : IUsagePricingRefreshService
{
    private const string AzureRetailFilter =
        "serviceName eq 'Foundry Models' and priceType eq 'Consumption'";
    private const int MaxPages = 100;

    public async Task<UsagePricingRefreshResult> RefreshFromAzureRetailAsync(
        string updatedBy,
        string sourceReference,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(updatedBy))
        {
            throw new ArgumentException("updatedBy is required.", nameof(updatedBy));
        }

        var client = httpClientFactory.CreateClient("azure-retail-prices");
        var requestUri = $"/api/retail/prices?$filter={Uri.EscapeDataString(AzureRetailFilter)}";
        var parsedRows = 0;
        var skippedRows = 0;
        var pageCount = 0;
        var aggregated = new Dictionary<(string Model, DateTimeOffset EffectiveFromUtc), PricePair>();

        while (!string.IsNullOrWhiteSpace(requestUri) && pageCount < MaxPages)
        {
            pageCount++;
            using var response = await client.GetAsync(requestUri, cancellationToken);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var payload = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            if (payload.RootElement.TryGetProperty("Items", out var items))
            {
                foreach (var item in items.EnumerateArray())
                {
                    if (!TryMapAzureRetailItem(item, out var mapped))
                    {
                        skippedRows++;
                        continue;
                    }

                    var key = (mapped.Model, mapped.EffectiveFromUtc);
                    if (!aggregated.TryGetValue(key, out var pair))
                    {
                        pair = new PricePair();
                        aggregated[key] = pair;
                    }

                    pair.Add(mapped);
                    parsedRows++;
                }
            }

            requestUri = payload.RootElement.TryGetProperty("NextPageLink", out var nextPageLink)
                ? nextPageLink.GetString()
                : null;
        }

        if (!string.IsNullOrWhiteSpace(requestUri))
        {
            throw new InvalidOperationException(
                $"Azure Retail Prices pagination exceeded the safety limit of {MaxPages} pages.");
        }

        var refreshedAtUtc = DateTimeOffset.UtcNow;
        var upserts = CreateUpserts(
            aggregated,
            updatedBy.Trim(),
            sourceReference,
            refreshedAtUtc);
        var changedRows = await pricingCatalogStore.UpsertCardsAsync(upserts, cancellationToken);
        return new UsagePricingRefreshResult(changedRows, parsedRows, skippedRows);
    }

    private static IReadOnlyList<UsagePricingCardUpsert> CreateUpserts(
        IReadOnlyDictionary<(string Model, DateTimeOffset EffectiveFromUtc), PricePair> aggregated,
        string updatedBy,
        string sourceReference,
        DateTimeOffset refreshedAtUtc)
    {
        var upserts = new List<UsagePricingCardUpsert>();

        foreach (var modelGroup in aggregated
                     .Where(item => item.Value.Input is not null && item.Value.Output is not null)
                     .GroupBy(item => item.Key.Model, StringComparer.OrdinalIgnoreCase))
        {
            var effectiveRates = modelGroup
                .OrderBy(item => item.Key.EffectiveFromUtc)
                .ToList();

            for (var index = 0; index < effectiveRates.Count; index++)
            {
                var item = effectiveRates[index];
                var effectiveToUtc = index + 1 < effectiveRates.Count
                    ? effectiveRates[index + 1].Key.EffectiveFromUtc
                    : (DateTimeOffset?)null;

                upserts.Add(new UsagePricingCardUpsert(
                    Provider: "azure_openai",
                    Model: item.Key.Model,
                    Operation: "chat",
                    InputUsdPer1MToken: item.Value.Input!.PricePer1MToken,
                    OutputUsdPer1MToken: item.Value.Output!.PricePer1MToken,
                    EffectiveFromUtc: item.Key.EffectiveFromUtc,
                    EffectiveToUtc: effectiveToUtc,
                    SourceType: "azure-retail-prices-api",
                    SourceReference: sourceReference,
                    SourceMetadataJson: JsonSerializer.Serialize(new
                    {
                        input = JsonSerializer.Deserialize<JsonElement>(item.Value.Input.RawJson),
                        output = JsonSerializer.Deserialize<JsonElement>(item.Value.Output.RawJson)
                    }),
                    IsOverride: false,
                    UpdatedBy: updatedBy,
                    UpdatedAtUtc: refreshedAtUtc));
            }
        }

        return upserts;
    }

    private static bool TryMapAzureRetailItem(JsonElement item, out AzureRetailPriceMappedItem mapped)
    {
        mapped = default!;

        if (!IsExpectedRetailItem(item) ||
            !TryGetString(item, "effectiveStartDate", out var effectiveStart) ||
            !DateTimeOffset.TryParse(
                effectiveStart,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var effectiveFromUtc) ||
            !TryGetPricePer1MToken(item, out var pricePer1MToken))
        {
            return false;
        }

        var armSkuName = GetString(item, "armSkuName");
        var skuName = GetString(item, "skuName");
        var meterName = GetString(item, "meterName");
        var productName = GetString(item, "productName");
        var pricingName = FirstNotEmpty(armSkuName, skuName, meterName);
        if (pricingName is null ||
            IsUnsupportedPricingVariant($"{armSkuName} {skuName} {meterName}") ||
            !TryGetDirection(pricingName, out var direction, out var directionIndex))
        {
            return false;
        }

        var model = CanonicalizeModel(pricingName[..directionIndex], productName);
        if (string.IsNullOrWhiteSpace(model))
        {
            return false;
        }

        mapped = new AzureRetailPriceMappedItem(
            model,
            direction,
            pricePer1MToken,
            effectiveFromUtc,
            GetPreferenceRank($"{armSkuName} {skuName} {meterName}"),
            item.GetRawText());
        return true;
    }

    private static bool IsExpectedRetailItem(JsonElement item)
    {
        var serviceName = GetString(item, "serviceName");
        if (serviceName is not null &&
            !string.Equals(serviceName, "Foundry Models", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var priceType = FirstNotEmpty(GetString(item, "priceType"), GetString(item, "type"));
        if (priceType is not null &&
            !string.Equals(priceType, "Consumption", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var currencyCode = GetString(item, "currencyCode");
        if (currencyCode is not null &&
            !string.Equals(currencyCode, "USD", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return !item.TryGetProperty("isPrimaryMeterRegion", out var primaryRegion) ||
               primaryRegion.ValueKind != JsonValueKind.False;
    }

    private static bool TryGetPricePer1MToken(JsonElement item, out double pricePer1MToken)
    {
        pricePer1MToken = 0;
        var priceElement = item.TryGetProperty("unitPrice", out var unitPrice)
            ? unitPrice
            : item.TryGetProperty("retailPrice", out var retailPrice)
                ? retailPrice
                : default;
        var unitOfMeasure = GetString(item, "unitOfMeasure");

        if (priceElement.ValueKind != JsonValueKind.Number ||
            !priceElement.TryGetDouble(out var price) ||
            price < 0 ||
            string.IsNullOrWhiteSpace(unitOfMeasure))
        {
            return false;
        }

        var normalizedUnit = unitOfMeasure.Replace(" ", string.Empty, StringComparison.Ordinal).ToLowerInvariant();
        var multiplier = normalizedUnit switch
        {
            var unit when unit.StartsWith("1m", StringComparison.Ordinal) => 1d,
            var unit when unit.StartsWith("100k", StringComparison.Ordinal) => 10d,
            var unit when unit.StartsWith("10k", StringComparison.Ordinal) => 100d,
            var unit when unit.StartsWith("1k", StringComparison.Ordinal) => 1_000d,
            var unit when unit is "1" or "1token" or "1tokens" => 1_000_000d,
            _ => 0d
        };

        if (multiplier == 0)
        {
            return false;
        }

        pricePer1MToken = price * multiplier;
        return true;
    }

    private static bool TryGetDirection(string pricingName, out string direction, out int directionIndex)
    {
        var match = DirectionMarkerRegex().Match(pricingName);
        if (!match.Success)
        {
            direction = string.Empty;
            directionIndex = -1;
            return false;
        }

        var marker = match.Groups["direction"].Value;
        direction = marker.StartsWith("o", StringComparison.OrdinalIgnoreCase) ? "output" : "input";
        directionIndex = match.Index;
        return true;
    }

    private static string CanonicalizeModel(string rawModel, string? productName)
    {
        var normalized = SeparatorRegex()
            .Replace(rawModel.Trim(' ', '-', '_'), "-")
            .ToLowerInvariant();

        if (productName?.Contains("OpenAI GPT5", StringComparison.OrdinalIgnoreCase) == true &&
            normalized.Length >= 2 &&
            normalized[0] == '5' &&
            char.IsDigit(normalized[1]) &&
            (normalized.Length == 2 || normalized[2] == '-'))
        {
            normalized = $"5.{normalized[1]}{normalized[2..]}";
        }

        normalized = normalized switch
        {
            var value when value.StartsWith("gpt4omini", StringComparison.Ordinal) =>
                $"gpt-4o-mini{value["gpt4omini".Length..]}",
            var value when value.StartsWith("gpt4o", StringComparison.Ordinal) =>
                $"gpt-4o{value["gpt4o".Length..]}",
            var value when value.StartsWith("gpt35", StringComparison.Ordinal) =>
                $"gpt-35{value["gpt35".Length..]}",
            var value when value.StartsWith("gpt", StringComparison.Ordinal) &&
                           value.Length > 3 &&
                           char.IsDigit(value[3]) =>
                $"gpt-{value[3..]}",
            _ => normalized
        };

        if (char.IsDigit(normalized.FirstOrDefault()) &&
            productName?.Contains("OpenAI GPT", StringComparison.OrdinalIgnoreCase) == true)
        {
            normalized = $"gpt-{normalized}";
        }

        return UsageModelIdentifier.Parse(normalized).Value;
    }

    private static bool IsUnsupportedPricingVariant(string pricingName) =>
        UnsupportedVariantRegex().IsMatch(pricingName);

    private static int GetPreferenceRank(string pricingName)
    {
        if (GlobalMarkerRegex().IsMatch(pricingName))
        {
            return 0;
        }

        if (DataZoneMarkerRegex().IsMatch(pricingName))
        {
            return 1;
        }

        if (RegionalMarkerRegex().IsMatch(pricingName))
        {
            return 2;
        }

        return 3;
    }

    private static string? GetString(JsonElement item, string propertyName) =>
        item.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static bool TryGetString(JsonElement item, string propertyName, out string value)
    {
        value = GetString(item, propertyName) ?? string.Empty;
        return value.Length > 0;
    }

    private static string? FirstNotEmpty(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

    [GeneratedRegex(
        @"(?<![A-Za-z0-9])(?<direction>input|inpt|inp|output|outpt|outp|opt)(?![A-Za-z0-9])",
        RegexOptions.IgnoreCase)]
    private static partial Regex DirectionMarkerRegex();

    [GeneratedRegex(@"[-_\s]+")]
    private static partial Regex SeparatorRegex();

    [GeneratedRegex(
        @"(?<![A-Za-z0-9])(batch|cached|cchd|cd|fine[-_\s]?tun(?:e|ed|ing)?|ft|training|hosting|grader|grdr|priority|prty|pp|audio|image|video|realtime|embedding|tool)(?![A-Za-z0-9])",
        RegexOptions.IgnoreCase)]
    private static partial Regex UnsupportedVariantRegex();

    [GeneratedRegex(@"(?<![A-Za-z0-9])(global|glbl|gl)(?![A-Za-z0-9])", RegexOptions.IgnoreCase)]
    private static partial Regex GlobalMarkerRegex();

    [GeneratedRegex(@"(?<![A-Za-z0-9])(data[-_\s]?zone|dzone|dz)(?![A-Za-z0-9])", RegexOptions.IgnoreCase)]
    private static partial Regex DataZoneMarkerRegex();

    [GeneratedRegex(@"(?<![A-Za-z0-9])(regional|regnl|reg)(?![A-Za-z0-9])", RegexOptions.IgnoreCase)]
    private static partial Regex RegionalMarkerRegex();

    private sealed class PricePair
    {
        public AzureRetailPriceMappedItem? Input { get; private set; }
        public AzureRetailPriceMappedItem? Output { get; private set; }

        public void Add(AzureRetailPriceMappedItem candidate)
        {
            if (candidate.Direction == "input")
            {
                Input = SelectPreferred(Input, candidate);
            }
            else
            {
                Output = SelectPreferred(Output, candidate);
            }
        }

        private static AzureRetailPriceMappedItem SelectPreferred(
            AzureRetailPriceMappedItem? current,
            AzureRetailPriceMappedItem candidate)
        {
            if (current is null ||
                candidate.PreferenceRank < current.PreferenceRank ||
                (candidate.PreferenceRank == current.PreferenceRank &&
                 candidate.PricePer1MToken < current.PricePer1MToken))
            {
                return candidate;
            }

            return current;
        }
    }

    private sealed record AzureRetailPriceMappedItem(
        string Model,
        string Direction,
        double PricePer1MToken,
        DateTimeOffset EffectiveFromUtc,
        int PreferenceRank,
        string RawJson);
}
