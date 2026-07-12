using Analytics.Api.Persistence;

namespace Analytics.Api.Usage;

public sealed class UsageTelemetryOptions
{
    public const string SectionName = "UsageTelemetry";
    public const string DefaultDatabasePath = "App_Data\\usage-telemetry.db";

    public string DatabasePath { get; set; } = DefaultDatabasePath;
    public UsageTelemetryRetentionOptions Retention { get; set; } = new();
    public UsagePricingRefreshOptions PricingRefresh { get; set; } = new();
}

public sealed class UsageTelemetryRetentionOptions
{
    public bool Enabled { get; set; } = true;
    public int RetentionDays { get; set; } = 90;
    public int MaxRowsPerRun { get; set; } = 5000;

    public UsageTelemetryRetentionPolicy ToPolicy() =>
        new(Enabled, RetentionDays, MaxRowsPerRun);
}

public sealed class UsagePricingRefreshOptions
{
    public bool Enabled { get; set; } = true;
    public int IntervalDays { get; set; } = 7;
    public string UpdatedBy { get; set; } = "system-weekly-refresh";
    public string SourceReference { get; set; } = "https://prices.azure.com/api/retail/prices";
}
