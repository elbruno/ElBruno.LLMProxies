namespace Analytics.Web.Services;

public sealed record UsageTelemetrySummaryResponse(
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    long EventCount,
    long InputTokens,
    long OutputTokens,
    long TotalTokens,
    double EstimatedUsdTotal,
    bool HasEstimateGaps,
    string EstimateDisclaimer,
    IReadOnlyList<UsageTelemetrySummaryRowResponse> Rows);

public sealed record UsageTelemetrySummaryRowResponse(
    string Proxy,
    string Provider,
    string Model,
    long EventCount,
    long InputTokens,
    long OutputTokens,
    long TotalTokens,
    bool EstimateAvailable,
    double? EstimatedUsd,
    string? EstimateUnavailableReason,
    bool IsPartialEstimate,
    long PricedEventCount,
    long UnpricedEventCount,
    string? RequestModel = null,
    string? ResponseModel = null);

public sealed record UsagePricingCardResponse(
    long Id,
    string Provider,
    string Model,
    string Operation,
    double InputUsdPer1MToken,
    double OutputUsdPer1MToken,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveToUtc,
    string SourceType,
    string SourceReference,
    string? SourceMetadataJson,
    bool IsOverride,
    string UpdatedBy,
    DateTimeOffset UpdatedAtUtc);

public sealed record UsagePricingRefreshRequest(
    string UpdatedBy,
    string? SourceReference);

public sealed record UsagePricingRefreshResponse(
    bool Applied,
    int ChangedRows,
    int ParsedRows,
    int SkippedRows,
    string Source);

public interface IUsageTelemetryApiClient
{
    Task<UsageTelemetrySummaryResponse> GetSummaryAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UsagePricingCardResponse>> GetPricingCardsAsync(CancellationToken cancellationToken = default);

    Task<UsagePricingRefreshResponse> RefreshAzureRetailPricingAsync(CancellationToken cancellationToken = default);
}
