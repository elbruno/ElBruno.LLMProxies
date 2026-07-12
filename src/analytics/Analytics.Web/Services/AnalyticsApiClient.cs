using System.Net.Http.Json;

namespace Analytics.Web.Services;

public sealed class UsageTelemetryApiClient(HttpClient httpClient) : IUsageTelemetryApiClient
{
    private readonly HttpClient _httpClient = httpClient;

    public async Task<UsageTelemetrySummaryResponse> GetSummaryAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetFromJsonAsync<UsageTelemetrySummaryResponse>(
            $"/usage/summary?fromUtc={Uri.EscapeDataString(fromUtc.ToString("O"))}&toUtc={Uri.EscapeDataString(toUtc.ToString("O"))}",
            cancellationToken);

        return response ?? throw new InvalidOperationException("Usage summary response was empty.");
    }

    public async Task<IReadOnlyList<UsagePricingCardResponse>> GetPricingCardsAsync(CancellationToken cancellationToken = default) =>
        await _httpClient.GetFromJsonAsync<IReadOnlyList<UsagePricingCardResponse>>("/usage/pricing/cards", cancellationToken)
        ?? [];

    public async Task<UsagePricingRefreshResponse> RefreshAzureRetailPricingAsync(CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            "/usage/pricing/refresh/azure-retail",
            new UsagePricingRefreshRequest(
                "analytics-web-manual-refresh",
                "https://prices.azure.com/api/retail/prices"),
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException(
                $"Azure Retail Prices refresh returned {(int)response.StatusCode} ({response.ReasonPhrase}). {detail}");
        }

        return await response.Content.ReadFromJsonAsync<UsagePricingRefreshResponse>(cancellationToken)
               ?? throw new InvalidOperationException("Pricing refresh response was empty.");
    }
}
