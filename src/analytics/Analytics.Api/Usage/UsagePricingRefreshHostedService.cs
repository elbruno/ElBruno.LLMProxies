using Microsoft.Extensions.Options;

namespace Analytics.Api.Usage;

public sealed class UsagePricingRefreshHostedService(
    IServiceScopeFactory scopeFactory,
    IOptions<UsageTelemetryOptions> options,
    ILogger<UsagePricingRefreshHostedService> logger) : BackgroundService
{
    private readonly UsagePricingRefreshOptions _refreshOptions = options.Value.PricingRefresh ?? new UsagePricingRefreshOptions();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_refreshOptions.Enabled)
        {
            logger.LogInformation("Usage pricing refresh hosted service is disabled.");
            return;
        }

        await RefreshOnceAsync(stoppingToken);

        var intervalDays = _refreshOptions.IntervalDays <= 0 ? 7 : _refreshOptions.IntervalDays;
        using var timer = new PeriodicTimer(TimeSpan.FromDays(intervalDays));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RefreshOnceAsync(stoppingToken);
        }
    }

    private async Task RefreshOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var refreshService = scope.ServiceProvider.GetRequiredService<IUsagePricingRefreshService>();
            var result = await refreshService.RefreshFromAzureRetailAsync(
                _refreshOptions.UpdatedBy,
                _refreshOptions.SourceReference,
                cancellationToken);

            logger.LogInformation(
                "Weekly Azure Retail refresh completed. ChangedRows={ChangedRows}, ParsedRows={ParsedRows}, SkippedRows={SkippedRows}. Manual overrides remain preserved by IsOverride precedence.",
                result.ChangedRows,
                result.ParsedRows,
                result.SkippedRows);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("Usage pricing refresh hosted service cancellation requested.");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Usage pricing refresh failed. The API keeps serving existing pricing cards.");
        }
    }
}
