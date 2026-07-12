using Analytics.Api.Persistence;
using Xunit;

namespace Analytics.Api.Tests;

public sealed class UsageCostEstimatorUnitTests
{
    private readonly UsageCostEstimator _estimator = new();

    [Fact]
    public void Estimate_SelectsRateByEffectiveDate()
    {
        var cards = new[]
        {
            CreateCard("azure_openai", "gpt-5-mini", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), 1.0, 2.0),
            CreateCard("azure_openai", "gpt-5-mini", new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero), 3.0, 4.0)
        };
        var usageEvents = new[]
        {
            CreateEvent("FoundryProxy", "azure_openai", "gpt-5-mini", new DateTimeOffset(2026, 6, 15, 0, 0, 0, TimeSpan.Zero), 1_000_000, 1_000_000)
        };

        var result = _estimator.Estimate(usageEvents, cards);
        var row = result.Rows.Single().Value;

        Assert.True(row.EstimateAvailable);
        Assert.NotNull(row.EstimatedUsd);
        Assert.Equal(7.0, row.EstimatedUsd!.Value, precision: 6);
    }

    [Fact]
    public void Estimate_BlocksLocalProviders()
    {
        var usageEvents = new[]
        {
            CreateEvent("OllamaProxy", "ollama", "llama3.1", DateTimeOffset.UtcNow, 1000, 1000)
        };

        var result = _estimator.Estimate(usageEvents, Array.Empty<UsagePricingCard>());
        var row = result.Rows.Single().Value;

        Assert.False(row.EstimateAvailable);
        Assert.Null(row.EstimatedUsd);
        Assert.Equal("provider-not-supported", row.EstimateUnavailableReason);
    }

    [Fact]
    public void Estimate_ReportsUnknownRatesForCloudProvider()
    {
        var usageEvents = new[]
        {
            CreateEvent("FoundryProxy", "azure_openai", "unknown-model", DateTimeOffset.UtcNow, 1000, 1000)
        };

        var result = _estimator.Estimate(usageEvents, Array.Empty<UsagePricingCard>());
        var row = result.Rows.Single().Value;

        Assert.False(row.EstimateAvailable);
        Assert.Null(row.EstimatedUsd);
        Assert.Equal("rate-not-found", row.EstimateUnavailableReason);
    }

    [Fact]
    public void Estimate_PrefersManualOverrideRate()
    {
        var effectiveFrom = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
        var cards = new[]
        {
            CreateCard("azure_openai", "gpt-5-mini", effectiveFrom, 2.0, 2.0, updatedAt: effectiveFrom, isOverride: false),
            CreateCard("azure_openai", "gpt-5-mini", effectiveFrom, 1.0, 1.0, updatedAt: effectiveFrom.AddMinutes(5), isOverride: true)
        };
        var usageEvents = new[]
        {
            CreateEvent("FoundryProxy", "azure_openai", "gpt-5-mini", effectiveFrom.AddDays(1), 1_000_000, 1_000_000)
        };

        var result = _estimator.Estimate(usageEvents, cards);
        var row = result.Rows.Single().Value;

        Assert.True(row.EstimateAvailable);
        Assert.NotNull(row.EstimatedUsd);
        Assert.Equal(2.0, row.EstimatedUsd!.Value, precision: 6);
    }

    [Fact]
    public void Estimate_PrefersManualOverrideAcrossEquivalentAzureVersionAliases()
    {
        var effectiveFrom = new DateTimeOffset(2024, 8, 6, 0, 0, 0, TimeSpan.Zero);
        var cards = new[]
        {
            CreateCard(
                "azure_openai",
                "gpt-4o-2024-08-06",
                effectiveFrom,
                10.0,
                10.0,
                updatedAt: effectiveFrom.AddMinutes(5)),
            CreateCard(
                "azure_openai",
                "gpt-4o-0806",
                effectiveFrom,
                1.0,
                1.0,
                updatedAt: effectiveFrom,
                isOverride: true)
        };
        var usageEvents = new[]
        {
            CreateEvent(
                "FoundryProxy",
                "azure_openai",
                "gpt-4o-2024-08-06",
                effectiveFrom.AddDays(1),
                1_000_000,
                1_000_000)
        };

        var row = _estimator.Estimate(usageEvents, cards).Rows.Single().Value;

        Assert.True(row.EstimateAvailable);
        Assert.Equal(2.0, row.EstimatedUsd!.Value, precision: 6);
    }

    [Theory]
    [InlineData("GPT4O_2024_08_06", "gpt-4o-0806")]
    [InlineData("gpt-4o-0806", "GPT 4O 2024 08 06")]
    public void Estimate_MatchesAzureCompactAndFullDateVersionsInBothDirections(
        string telemetryModel,
        string pricingModel)
    {
        var effectiveFrom = new DateTimeOffset(2024, 8, 6, 0, 0, 0, TimeSpan.Zero);
        var cards = new[]
        {
            CreateCard("azure_openai", pricingModel, effectiveFrom, 1.25, 5.0)
        };
        var usageEvents = new[]
        {
            CreateEvent(
                "FoundryProxy",
                "azure_openai",
                telemetryModel,
                effectiveFrom.AddDays(1),
                1_000_000,
                1_000_000)
        };

        var row = _estimator.Estimate(usageEvents, cards).Rows.Single().Value;

        Assert.True(row.EstimateAvailable);
        Assert.Equal(6.25, row.EstimatedUsd!.Value, precision: 6);
    }

    [Theory]
    [InlineData("gpt-4o-2024-08-06", "gpt-4o-1120")]
    [InlineData("gpt-4o-2025-08-06", "gpt-4o-0806")]
    [InlineData("gpt-4o-mini-2024-08-06", "gpt-4o-0806")]
    [InlineData("gpt-4o", "gpt-4o-0806")]
    public void Estimate_DoesNotMatchDifferentModelsOrVersions(string telemetryModel, string pricingModel)
    {
        var effectiveFrom = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var cards = new[]
        {
            CreateCard("azure_openai", pricingModel, effectiveFrom, 1.0, 1.0)
        };
        var usageEvents = new[]
        {
            CreateEvent(
                "FoundryProxy",
                "azure_openai",
                telemetryModel,
                effectiveFrom.AddDays(1),
                1_000_000,
                1_000_000)
        };

        var row = _estimator.Estimate(usageEvents, cards).Rows.Single().Value;

        Assert.False(row.EstimateAvailable);
        Assert.Null(row.EstimatedUsd);
        Assert.Equal("rate-not-found", row.EstimateUnavailableReason);
    }

    [Fact]
    public void Estimate_MatchesVersionedTelemetryModelToBasePricingModel()
    {
        var effectiveFrom = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var cards = new[]
        {
            CreateCard("azure_openai", "gpt-5-mini", effectiveFrom, 2.0, 4.0)
        };
        var usageEvents = new[]
        {
            CreateEvent(
                "FoundryProxy",
                "azure_openai",
                "gpt-5-mini-2025-08-07",
                effectiveFrom.AddDays(1),
                1_000_000,
                1_000_000)
        };

        var row = _estimator.Estimate(usageEvents, cards).Rows.Single().Value;

        Assert.True(row.EstimateAvailable);
        Assert.Equal(6.0, row.EstimatedUsd!.Value, precision: 6);
    }

    [Fact]
    public void Estimate_PrefersExactVersionMatchOverEquivalentAlias()
    {
        var effectiveFrom = new DateTimeOffset(2024, 8, 6, 0, 0, 0, TimeSpan.Zero);
        var cards = new[]
        {
            CreateCard("azure_openai", "gpt-4o-0806", effectiveFrom, 20.0, 20.0, updatedAt: effectiveFrom.AddHours(1)),
            CreateCard("azure_openai", "gpt-4o-2024-08-06", effectiveFrom, 1.0, 2.0, updatedAt: effectiveFrom)
        };
        var usageEvents = new[]
        {
            CreateEvent(
                "FoundryProxy",
                "azure_openai",
                "gpt-4o-2024-08-06",
                effectiveFrom.AddDays(1),
                1_000_000,
                1_000_000)
        };

        var row = _estimator.Estimate(usageEvents, cards).Rows.Single().Value;

        Assert.True(row.EstimateAvailable);
        Assert.Equal(3.0, row.EstimatedUsd!.Value, precision: 6);
    }

    [Fact]
    public void Estimate_AzureVersionAliasStillSelectsRateByEffectiveDate()
    {
        var firstEffectiveFrom = new DateTimeOffset(2024, 8, 6, 0, 0, 0, TimeSpan.Zero);
        var currentEffectiveFrom = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var cards = new[]
        {
            CreateCard("azure_openai", "gpt-4o-0806", firstEffectiveFrom, 1.0, 2.0),
            CreateCard("azure_openai", "gpt-4o-0806", currentEffectiveFrom, 3.0, 4.0)
        };
        var usageEvents = new[]
        {
            CreateEvent(
                "FoundryProxy",
                "azure_openai",
                "gpt-4o-2024-08-06",
                currentEffectiveFrom.AddDays(1),
                1_000_000,
                1_000_000)
        };

        var row = _estimator.Estimate(usageEvents, cards).Rows.Single().Value;

        Assert.True(row.EstimateAvailable);
        Assert.Equal(7.0, row.EstimatedUsd!.Value, precision: 6);
    }

    [Fact]
    public void Estimate_UnversionedModelMatchesOnlyExactUnversionedCard()
    {
        var effectiveFrom = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var cards = new[]
        {
            CreateCard("azure_openai", "GPT_4O", effectiveFrom, 1.0, 2.0),
            CreateCard("azure_openai", "gpt-4o-0806", effectiveFrom, 20.0, 20.0)
        };
        var usageEvents = new[]
        {
            CreateEvent(
                "FoundryProxy",
                "azure_openai",
                "gpt 4o",
                effectiveFrom.AddDays(1),
                1_000_000,
                1_000_000)
        };

        var row = _estimator.Estimate(usageEvents, cards).Rows.Single().Value;

        Assert.True(row.EstimateAvailable);
        Assert.Equal(3.0, row.EstimatedUsd!.Value, precision: 6);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Estimate_MixedPricedAndUnpricedEvents_ReturnsOrderIndependentPartialEstimate(bool reverseOrder)
    {
        var effectiveFrom = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
        var cards = new[]
        {
            CreateCard("azure_openai", "gpt-5-mini", effectiveFrom, 2.0, 4.0)
        };
        var priced = CreateEvent(
            "FoundryProxy",
            "azure_openai",
            "gpt-5-mini",
            effectiveFrom.AddDays(1),
            1_000_000,
            500_000);
        var unpriced = CreateEvent(
            "FoundryProxy",
            "azure_openai",
            "gpt-5-mini",
            effectiveFrom.AddDays(-1),
            1_000_000,
            500_000);
        var usageEvents = reverseOrder ? new[] { unpriced, priced } : new[] { priced, unpriced };

        var result = _estimator.Estimate(usageEvents, cards);
        var row = result.Rows.Single().Value;

        Assert.False(row.EstimateAvailable);
        Assert.True(row.IsPartialEstimate);
        Assert.Equal(1, row.PricedEventCount);
        Assert.Equal(1, row.UnpricedEventCount);
        Assert.Equal("partial-rate-coverage", row.EstimateUnavailableReason);
        Assert.Equal(4.0, row.EstimatedUsd!.Value, precision: 6);
        Assert.Equal(4.0, result.EstimatedUsdTotal, precision: 6);
        Assert.True(result.HasEstimateGaps);
    }

    private static UsageTelemetryEventWindowItem CreateEvent(
        string proxy,
        string provider,
        string model,
        DateTimeOffset occurredAtUtc,
        long inputTokens,
        long outputTokens) =>
        new(
            occurredAtUtc,
            proxy,
            provider,
            model,
            inputTokens,
            outputTokens,
            inputTokens + outputTokens);

    private static UsagePricingCard CreateCard(
        string provider,
        string model,
        DateTimeOffset effectiveFromUtc,
        double inputRate,
        double outputRate,
        DateTimeOffset? updatedAt = null,
        bool isOverride = false) =>
        new(
            Id: 1,
            Provider: provider,
            Model: model,
            Operation: "chat",
            InputUsdPer1MToken: inputRate,
            OutputUsdPer1MToken: outputRate,
            EffectiveFromUtc: effectiveFromUtc,
            EffectiveToUtc: null,
            SourceType: isOverride ? "manual-override" : "azure-retail-prices-api",
            SourceReference: "test",
            SourceMetadataJson: null,
            IsOverride: isOverride,
            UpdatedBy: "tests",
            UpdatedAtUtc: updatedAt ?? DateTimeOffset.UtcNow);
}
