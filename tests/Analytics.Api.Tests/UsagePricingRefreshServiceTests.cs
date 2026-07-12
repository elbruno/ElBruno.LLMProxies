using System.Net;
using System.Text;
using Analytics.Api.Persistence;
using Analytics.Api.Usage;
using Xunit;

namespace Analytics.Api.Tests;

public sealed class UsagePricingRefreshServiceTests
{
    [Fact]
    public async Task RefreshFromAzureRetailAsync_MapsFoundryModelsAndTokenUnitsDeterministically()
    {
        var page1 = """
            {
              "Items": [
                {
                  "currencyCode": "USD",
                  "serviceName": "Foundry Models",
                  "productName": "Azure OpenAI GPT5",
                  "armSkuName": "GPT 5 Mini Inpt DZone",
                  "meterName": "GPT 5 Mini Inpt DZone 1M Tokens",
                  "unitOfMeasure": "1M",
                  "unitPrice": 0.275,
                  "effectiveStartDate": "2025-08-01T00:00:00Z",
                  "type": "Consumption",
                  "isPrimaryMeterRegion": true
                },
                {
                  "currencyCode": "USD",
                  "serviceName": "Foundry Models",
                  "productName": "Azure OpenAI GPT5",
                  "armSkuName": "GPT 5 Mini Inpt Glbl",
                  "meterName": "GPT 5 Mini Inpt Glbl 1M Tokens",
                  "unitOfMeasure": "1M",
                  "unitPrice": 0.25,
                  "effectiveStartDate": "2025-08-01T00:00:00Z",
                  "type": "Consumption",
                  "isPrimaryMeterRegion": true
                },
                {
                  "currencyCode": "USD",
                  "serviceName": "Foundry Models",
                  "productName": "Azure OpenAI GPT5",
                  "armSkuName": "GPT 5 Mini outpt Glbl",
                  "meterName": "GPT 5 Mini outpt Glbl 1M Tokens",
                  "unitOfMeasure": "1M",
                  "unitPrice": 2.0,
                  "effectiveStartDate": "2025-08-01T00:00:00Z",
                  "type": "Consumption",
                  "isPrimaryMeterRegion": true
                },
                {
                  "currencyCode": "USD",
                  "serviceName": "Foundry Models",
                  "productName": "Azure OpenAI",
                  "armSkuName": "gpt-4.1 Inp regnl",
                  "meterName": "gpt-4.1 Inp regnl Tokens",
                  "unitOfMeasure": "1K",
                  "unitPrice": 0.002,
                  "effectiveStartDate": "2025-05-01T00:00:00Z",
                  "type": "Consumption",
                  "isPrimaryMeterRegion": true
                },
                {
                  "currencyCode": "USD",
                  "serviceName": "Foundry Models",
                  "productName": "Azure OpenAI",
                  "armSkuName": "gpt-4.1 Batch Inp glbl",
                  "meterName": "gpt-4.1 Batch Inp glbl Tokens",
                  "unitOfMeasure": "1K",
                  "unitPrice": 0.001,
                  "effectiveStartDate": "2025-05-01T00:00:00Z",
                  "type": "Consumption",
                  "isPrimaryMeterRegion": true
                },
                {
                  "currencyCode": "USD",
                  "serviceName": "Foundry Models",
                  "productName": "Azure OpenAI GPT5",
                  "armSkuName": "54 inp Gl",
                  "meterName": "5.4 inp Gl 1M Tokens",
                  "unitOfMeasure": "1M",
                  "unitPrice": 2.5,
                  "effectiveStartDate": "2026-07-01T00:00:00Z",
                  "type": "Consumption",
                  "isPrimaryMeterRegion": true
                },
                {
                  "currencyCode": "USD",
                  "serviceName": "Foundry Models",
                  "productName": "Azure OpenAI GPT5",
                  "armSkuName": "54 opt Gl",
                  "meterName": "5.4 opt Gl 1M Tokens",
                  "unitOfMeasure": "1M",
                  "unitPrice": 15.0,
                  "effectiveStartDate": "2026-07-01T00:00:00Z",
                  "type": "Consumption",
                  "isPrimaryMeterRegion": true
                }
              ],
              "NextPageLink": "https://prices.azure.com/page-2"
            }
            """;
        var page2 = """
            {
              "Items": [
                {
                  "currencyCode": "USD",
                  "serviceName": "Foundry Models",
                  "productName": "Azure OpenAI",
                  "armSkuName": "gpt-4.1 Outp regnl",
                  "meterName": "gpt-4.1 Outp regnl Tokens",
                  "unitOfMeasure": "1K",
                  "unitPrice": 0.008,
                  "effectiveStartDate": "2025-05-01T00:00:00Z",
                  "type": "Consumption",
                  "isPrimaryMeterRegion": true
                },
                {
                  "currencyCode": "USD",
                  "serviceName": "Foundry Models",
                  "productName": "Azure Phi Models",
                  "armSkuName": "Phi-4-mini-reasoning-Input",
                  "meterName": "Phi-4-mini-reasoning-Input Tokens",
                  "unitOfMeasure": "1K",
                  "unitPrice": 0.000075,
                  "effectiveStartDate": "2025-05-01T00:00:00Z",
                  "type": "Consumption",
                  "isPrimaryMeterRegion": true
                },
                {
                  "currencyCode": "USD",
                  "serviceName": "Foundry Models",
                  "productName": "Azure Phi Models",
                  "armSkuName": "Phi-4-mini-reasoning-Output",
                  "meterName": "Phi-4-mini-reasoning-Output Tokens",
                  "unitOfMeasure": "1K",
                  "unitPrice": 0.0005,
                  "effectiveStartDate": "2025-05-01T00:00:00Z",
                  "type": "Consumption",
                  "isPrimaryMeterRegion": true
                },
                {
                  "currencyCode": "USD",
                  "serviceName": "Foundry Models",
                  "productName": "Azure OpenAI GPT5",
                  "armSkuName": "GPT 5 Mini Inpt Glbl",
                  "meterName": "GPT 5 Mini Inpt Glbl 1M Tokens",
                  "unitOfMeasure": "1M",
                  "unitPrice": 0.20,
                  "effectiveStartDate": "2026-01-01T00:00:00Z",
                  "type": "Consumption",
                  "isPrimaryMeterRegion": true
                },
                {
                  "currencyCode": "USD",
                  "serviceName": "Foundry Models",
                  "productName": "Azure OpenAI GPT5",
                  "armSkuName": "GPT 5 Mini outpt Glbl",
                  "meterName": "GPT 5 Mini outpt Glbl 1M Tokens",
                  "unitOfMeasure": "1M",
                  "unitPrice": 1.80,
                  "effectiveStartDate": "2026-01-01T00:00:00Z",
                  "type": "Consumption",
                  "isPrimaryMeterRegion": true
                }
              ],
              "NextPageLink": null
            }
            """;
        var handler = new StubHttpMessageHandler(page1, page2);
        var store = new CapturingPricingCatalogStore();
        var service = new UsagePricingRefreshService(
            new StubHttpClientFactory(handler),
            store);

        var result = await service.RefreshFromAzureRetailAsync(
            "pricing-tests",
            "https://prices.azure.com/api/retail/prices",
            CancellationToken.None);

        Assert.Equal(5, result.ChangedRows);
        Assert.Equal(11, result.ParsedRows);
        Assert.Equal(1, result.SkippedRows);
        Assert.Equal(2, handler.RequestUris.Count);
        Assert.Contains(
            "serviceName eq 'Foundry Models' and priceType eq 'Consumption'",
            Uri.UnescapeDataString(handler.RequestUris[0].Query));

        var oldGpt5 = Assert.Single(store.Cards, card =>
            card.Model == "gpt-5-mini" &&
            card.EffectiveFromUtc == new DateTimeOffset(2025, 8, 1, 0, 0, 0, TimeSpan.Zero));
        Assert.Equal(0.25, oldGpt5.InputUsdPer1MToken, precision: 6);
        Assert.Equal(2.0, oldGpt5.OutputUsdPer1MToken, precision: 6);
        Assert.Equal(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), oldGpt5.EffectiveToUtc);

        var currentGpt5 = Assert.Single(store.Cards, card =>
            card.Model == "gpt-5-mini" &&
            card.EffectiveFromUtc == new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        Assert.Equal(0.20, currentGpt5.InputUsdPer1MToken, precision: 6);
        Assert.Equal(1.80, currentGpt5.OutputUsdPer1MToken, precision: 6);
        Assert.Null(currentGpt5.EffectiveToUtc);

        var gpt41 = Assert.Single(store.Cards, card => card.Model == "gpt-4.1");
        Assert.Equal(2.0, gpt41.InputUsdPer1MToken, precision: 6);
        Assert.Equal(8.0, gpt41.OutputUsdPer1MToken, precision: 6);

        var phi4 = Assert.Single(store.Cards, card => card.Model == "phi-4-mini-reasoning");
        Assert.Equal(0.075, phi4.InputUsdPer1MToken, precision: 6);
        Assert.Equal(0.5, phi4.OutputUsdPer1MToken, precision: 6);

        var gpt54 = Assert.Single(store.Cards, card => card.Model == "gpt-5.4");
        Assert.Equal(2.5, gpt54.InputUsdPer1MToken, precision: 6);
        Assert.Equal(15.0, gpt54.OutputUsdPer1MToken, precision: 6);
        Assert.All(store.Cards, card => Assert.False(card.IsOverride));
    }

    private sealed class StubHttpMessageHandler(params string[] pages) : HttpMessageHandler
    {
        private int _pageIndex;

        public List<Uri> RequestUris { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUris.Add(request.RequestUri!);
            var page = pages[Math.Min(_pageIndex, pages.Length - 1)];
            _pageIndex++;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(page, Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            new(handler, disposeHandler: false)
            {
                BaseAddress = new Uri("https://prices.azure.com")
            };
    }

    private sealed class CapturingPricingCatalogStore : IUsagePricingCatalogStore
    {
        public IReadOnlyList<UsagePricingCardUpsert> Cards { get; private set; } = [];

        public Task<IReadOnlyList<UsagePricingCard>> GetCardsAsync(
            string? provider,
            string? model,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<UsagePricingCard>>([]);

        public Task<int> UpsertCardsAsync(
            IEnumerable<UsagePricingCardUpsert> cards,
            CancellationToken cancellationToken)
        {
            Cards = cards.ToList();
            return Task.FromResult(Cards.Count);
        }
    }
}
