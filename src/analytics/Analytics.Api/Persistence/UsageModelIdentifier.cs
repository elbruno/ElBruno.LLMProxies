using System.Globalization;
using System.Text.RegularExpressions;

namespace Analytics.Api.Persistence;

public enum UsageModelMatch
{
    None,
    BaseModelFallback,
    EquivalentVersion,
    Exact
}

public readonly partial record struct UsageModelIdentifier
{
    private const int AzureCompactVersionYear = 2024;

    private UsageModelIdentifier(
        string value,
        string baseModel,
        DateOnly? fullVersion,
        MonthDay? compactVersion)
    {
        Value = value;
        BaseModel = baseModel;
        FullVersion = fullVersion;
        CompactVersion = compactVersion;
    }

    public string Value { get; }

    private string BaseModel { get; }

    private DateOnly? FullVersion { get; }

    private MonthDay? CompactVersion { get; }

    public static UsageModelIdentifier Parse(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var normalized = SeparatorRegex()
            .Replace(value.Trim(' ', '-', '_'), "-")
            .ToLowerInvariant();

        normalized = normalized switch
        {
            var model when model.StartsWith("gpt4omini", StringComparison.Ordinal) =>
                $"gpt-4o-mini{model["gpt4omini".Length..]}",
            var model when model.StartsWith("gpt4o", StringComparison.Ordinal) =>
                $"gpt-4o{model["gpt4o".Length..]}",
            var model when model.StartsWith("gpt35", StringComparison.Ordinal) =>
                $"gpt-35{model["gpt35".Length..]}",
            var model when model.StartsWith("gpt", StringComparison.Ordinal) &&
                           model.Length > 3 &&
                           char.IsDigit(model[3]) =>
                $"gpt-{model[3..]}",
            _ => normalized
        };

        normalized = SeparatorRegex().Replace(normalized, "-").Trim('-');

        var fullVersionMatch = FullVersionRegex().Match(normalized);
        if (fullVersionMatch.Success &&
            DateOnly.TryParseExact(
                fullVersionMatch.Groups["version"].Value,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var fullVersion))
        {
            return new UsageModelIdentifier(
                normalized,
                fullVersionMatch.Groups["base"].Value,
                fullVersion,
                null);
        }

        var compactVersionMatch = CompactVersionRegex().Match(normalized);
        if (compactVersionMatch.Success &&
            MonthDay.TryParse(compactVersionMatch.Groups["version"].Value, out var compactVersion))
        {
            return new UsageModelIdentifier(
                normalized,
                compactVersionMatch.Groups["base"].Value,
                null,
                compactVersion);
        }

        return new UsageModelIdentifier(normalized, normalized, null, null);
    }

    public UsageModelMatch Match(UsageModelIdentifier other)
    {
        if (string.Equals(Value, other.Value, StringComparison.Ordinal))
        {
            return UsageModelMatch.Exact;
        }

        if (!string.Equals(BaseModel, other.BaseModel, StringComparison.Ordinal))
        {
            return UsageModelMatch.None;
        }

        if (FullVersion is { } fullVersion &&
            other.CompactVersion is { } compactVersion &&
            IsAzureCompactVersionAlias(fullVersion, compactVersion))
        {
            return UsageModelMatch.EquivalentVersion;
        }

        if (CompactVersion is { } thisCompactVersion &&
            other.FullVersion is { } otherFullVersion &&
            IsAzureCompactVersionAlias(otherFullVersion, thisCompactVersion))
        {
            return UsageModelMatch.EquivalentVersion;
        }

        // Fallback for versioned telemetry IDs when pricing cards only have base model IDs
        // (example: gpt-5-mini-2025-08-07 -> gpt-5-mini).
        if (HasVersion() && !other.HasVersion())
        {
            return UsageModelMatch.BaseModelFallback;
        }

        return UsageModelMatch.None;
    }

    public override string ToString() => Value;

    private static bool IsAzureCompactVersionAlias(DateOnly fullVersion, MonthDay compactVersion) =>
        fullVersion.Year == AzureCompactVersionYear &&
        fullVersion.Month == compactVersion.Month &&
        fullVersion.Day == compactVersion.Day;

    private bool HasVersion() => FullVersion is not null || CompactVersion is not null;

    [GeneratedRegex(@"[-_\s]+")]
    private static partial Regex SeparatorRegex();

    [GeneratedRegex(@"^(?<base>.+)-(?<version>\d{4}-\d{2}-\d{2})$")]
    private static partial Regex FullVersionRegex();

    [GeneratedRegex(@"^(?<base>.+)-(?<version>\d{4})$")]
    private static partial Regex CompactVersionRegex();

    private readonly record struct MonthDay(int Month, int Day)
    {
        public static bool TryParse(string value, out MonthDay monthDay)
        {
            monthDay = default;
            if (value.Length != 4 ||
                !int.TryParse(value[..2], NumberStyles.None, CultureInfo.InvariantCulture, out var month) ||
                !int.TryParse(value[2..], NumberStyles.None, CultureInfo.InvariantCulture, out var day))
            {
                return false;
            }

            try
            {
                _ = new DateOnly(AzureCompactVersionYear, month, day);
                monthDay = new MonthDay(month, day);
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
        }
    }
}
