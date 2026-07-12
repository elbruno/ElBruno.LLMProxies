namespace Analytics.Api.Persistence;

public sealed class UsageCostEstimator : IUsageCostEstimator
{
    public UsageEstimateSummary Estimate(
        IReadOnlyList<UsageTelemetryEventWindowItem> events,
        IReadOnlyList<UsagePricingCard> cards)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(cards);

        var grouped = new Dictionary<(string Proxy, string Provider, string Model), EstimateAccumulator>();

        foreach (var usageEvent in events)
        {
            var key = (usageEvent.Proxy, usageEvent.Provider, usageEvent.Model);
            if (!grouped.TryGetValue(key, out var accumulator))
            {
                accumulator = new EstimateAccumulator();
                grouped[key] = accumulator;
            }

            if (!IsEstimateAllowedForProvider(usageEvent.Provider))
            {
                accumulator.AddUnpriced("provider-not-supported");
                continue;
            }

            var matchedCard = SelectBestCard(cards, usageEvent.Provider, usageEvent.Model, usageEvent.OccurredAtUtc);
            if (matchedCard is null)
            {
                accumulator.AddUnpriced("rate-not-found");
                continue;
            }

            var estimatedUsd =
                (usageEvent.InputTokens / 1_000_000d) * matchedCard.InputUsdPer1MToken +
                (usageEvent.OutputTokens / 1_000_000d) * matchedCard.OutputUsdPer1MToken;

            accumulator.AddPriced(estimatedUsd);
        }

        var rows = new Dictionary<(string Proxy, string Provider, string Model), UsageEstimateRow>();
        foreach (var item in grouped)
        {
            var isPartial = item.Value.PricedEventCount > 0 && item.Value.UnpricedEventCount > 0;
            var estimateAvailable = item.Value.UnpricedEventCount == 0;
            rows[item.Key] = new UsageEstimateRow(
                item.Key.Proxy,
                item.Key.Provider,
                item.Key.Model,
                estimateAvailable,
                item.Value.PricedEventCount > 0 ? Math.Round(item.Value.EstimatedUsd, 8) : null,
                estimateAvailable ? null : isPartial ? "partial-rate-coverage" : item.Value.UnavailableReason ?? "rate-not-found",
                isPartial,
                item.Value.PricedEventCount,
                item.Value.UnpricedEventCount);
        }

        var total = rows.Values
            .Where(r => r.EstimatedUsd.HasValue)
            .Sum(r => r.EstimatedUsd!.Value);
        var hasGaps = rows.Values.Any(r => r.UnpricedEventCount > 0);
        return new UsageEstimateSummary(Math.Round(total, 8), hasGaps, rows);
    }

    public static UsagePricingCard? SelectBestCard(
        IReadOnlyList<UsagePricingCard> cards,
        string provider,
        string model,
        DateTimeOffset occurredAtUtc)
    {
        var usageModel = UsageModelIdentifier.Parse(model);

        return cards
            .Select(card => new
            {
                Card = card,
                Match = usageModel.Match(UsageModelIdentifier.Parse(card.Model))
            })
            .Where(candidate =>
                Normalize(candidate.Card.Provider) == Normalize(provider) &&
                candidate.Match != UsageModelMatch.None &&
                string.Equals(candidate.Card.Operation, "chat", StringComparison.OrdinalIgnoreCase) &&
                candidate.Card.EffectiveFromUtc <= occurredAtUtc &&
                (candidate.Card.EffectiveToUtc is null || occurredAtUtc < candidate.Card.EffectiveToUtc.Value))
            .OrderByDescending(candidate => candidate.Card.IsOverride)
            .ThenByDescending(candidate => candidate.Match)
            .ThenByDescending(candidate => candidate.Card.EffectiveFromUtc)
            .ThenByDescending(candidate => candidate.Card.UpdatedAtUtc)
            .Select(candidate => candidate.Card)
            .FirstOrDefault();
    }

    public static bool IsEstimateAllowedForProvider(string provider)
    {
        var normalized = Normalize(provider);
        return normalized is "azure_openai" or "azure-openai" or "foundry" or "foundry-cloud";
    }

    private static string Normalize(string value) => value.Trim().ToLowerInvariant();

    private sealed class EstimateAccumulator
    {
        public double EstimatedUsd { get; private set; }
        public long PricedEventCount { get; private set; }
        public long UnpricedEventCount { get; private set; }
        public string? UnavailableReason { get; private set; }

        public void AddPriced(double estimatedUsd)
        {
            EstimatedUsd += estimatedUsd;
            PricedEventCount++;
        }

        public void AddUnpriced(string reason)
        {
            UnpricedEventCount++;
            UnavailableReason ??= reason;
        }
    }
}
