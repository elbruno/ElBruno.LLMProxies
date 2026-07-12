using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Google.Protobuf;
using OpenTelemetry.Proto.Collector.Trace.V1;
using OpenTelemetry.Proto.Common.V1;
using OpenTelemetry.Proto.Resource.V1;
using OpenTelemetry.Proto.Trace.V1;
using Xunit;

namespace Analytics.Api.Tests;

public sealed class UsageTelemetryOtlpIntegrationTests
{
    [Fact]
    public async Task OtlpTraces_MapsSpanUsageIntoSummary()
    {
        using var factory = AnalyticsApiWebApplicationFactory.Create();
        var client = factory.CreateClient();

        var response = await PostTracesAsync(client, CreateTraceRequest(
            traceIdHex: "00112233445566778899AABBCCDDEEFF",
            spanIdHex: "0011223344556677"));

        Assert.Null(response.PartialSuccess);

        var summary = await GetSummaryAsync(client);
        Assert.Equal(1, summary.GetProperty("eventCount").GetInt64());
        Assert.Equal(55, summary.GetProperty("totalTokens").GetInt64());

        var row = summary.GetProperty("rows").EnumerateArray().Single();
        Assert.Equal("FoundryProxy", row.GetProperty("proxy").GetString());
        Assert.Equal("azure_openai", row.GetProperty("provider").GetString());
        Assert.Equal("gpt-5-mini", row.GetProperty("model").GetString());
    }

    [Fact]
    public async Task OtlpTraces_DeduplicatesByTraceAndSpanIdentity()
    {
        using var factory = AnalyticsApiWebApplicationFactory.Create();
        var client = factory.CreateClient();
        var request = CreateTraceRequest(
            traceIdHex: "00112233445566778899AABBCCDDEEFF",
            spanIdHex: "8899AABBCCDDEEFF");

        await PostTracesAsync(client, request);
        await PostTracesAsync(client, request);

        var summary = await GetSummaryAsync(client);
        Assert.Equal(1, summary.GetProperty("eventCount").GetInt64());
        Assert.Equal(55, summary.GetProperty("totalTokens").GetInt64());
    }

    [Fact]
    public async Task OtlpTraces_MalformedUsageIsRejectedWithPartialSuccess()
    {
        using var factory = AnalyticsApiWebApplicationFactory.Create();
        var client = factory.CreateClient();
        var malformed = CreateTraceRequest(
            traceIdHex: "FF112233445566778899AABBCCDDEEFF",
            spanIdHex: "AABBCCDDEEFF0011",
            inputTokens: -1,
            outputTokens: 2,
            totalTokens: 1);

        var response = await PostTracesAsync(client, malformed);

        Assert.NotNull(response.PartialSuccess);
        Assert.Equal(1, response.PartialSuccess!.RejectedSpans);
        Assert.Contains("rejected=1", response.PartialSuccess.ErrorMessage);

        var summary = await GetSummaryAsync(client);
        Assert.Equal(0, summary.GetProperty("eventCount").GetInt64());
    }

    [Fact]
    public async Task OtlpTraces_MissingUsageIsIgnoredAndReported()
    {
        using var factory = AnalyticsApiWebApplicationFactory.Create();
        var client = factory.CreateClient();
        var request = CreateTraceRequest(
            traceIdHex: "AA112233445566778899AABBCCDDEEFF",
            spanIdHex: "CCDDEEFF00112233",
            inputTokens: null,
            outputTokens: null,
            totalTokens: null);

        var response = await PostTracesAsync(client, request);

        Assert.NotNull(response.PartialSuccess);
        Assert.Equal(0, response.PartialSuccess!.RejectedSpans);
        Assert.Contains("ignored=1", response.PartialSuccess.ErrorMessage);

        var summary = await GetSummaryAsync(client);
        Assert.Equal(0, summary.GetProperty("eventCount").GetInt64());
    }

    private static ExportTraceServiceRequest CreateTraceRequest(
        string traceIdHex,
        string spanIdHex,
        long? inputTokens = 33,
        long? outputTokens = 22,
        long? totalTokens = 55)
    {
        var span = new Span
        {
            Name = "chat gpt-5-mini",
            Kind = Span.Types.SpanKind.Client,
            TraceId = ByteString.CopyFrom(Convert.FromHexString(traceIdHex)),
            SpanId = ByteString.CopyFrom(Convert.FromHexString(spanIdHex)),
            StartTimeUnixNano = ToUnixNanoseconds(DateTimeOffset.UtcNow.AddMilliseconds(-100)),
            EndTimeUnixNano = ToUnixNanoseconds(DateTimeOffset.UtcNow),
            Status = new Status
            {
                Code = Status.Types.StatusCode.Ok
            }
        };

        span.Attributes.Add(StringAttribute("llm.proxy", "FoundryProxy"));
        span.Attributes.Add(StringAttribute("gen_ai.system", "azure_openai"));
        span.Attributes.Add(StringAttribute("gen_ai.operation.name", "chat"));
        span.Attributes.Add(StringAttribute("gen_ai.request.model", "gpt-5-mini"));
        span.Attributes.Add(StringAttribute("gen_ai.response.model", "gpt-5-mini"));
        span.Attributes.Add(IntAttribute("http.response.status_code", 200));

        if (inputTokens.HasValue)
        {
            span.Attributes.Add(IntAttribute("gen_ai.usage.input_tokens", inputTokens.Value));
        }

        if (outputTokens.HasValue)
        {
            span.Attributes.Add(IntAttribute("gen_ai.usage.output_tokens", outputTokens.Value));
        }

        if (totalTokens.HasValue)
        {
            span.Attributes.Add(IntAttribute("gen_ai.usage.total_tokens", totalTokens.Value));
        }

        var request = new ExportTraceServiceRequest();
        request.ResourceSpans.Add(new ResourceSpans
        {
            Resource = new Resource
            {
                Attributes = { StringAttribute("service.name", "FoundryProxy") }
            },
            ScopeSpans =
            {
                new ScopeSpans
                {
                    Spans = { span }
                }
            }
        });

        return request;
    }

    private static async Task<ExportTraceServiceResponse> PostTracesAsync(HttpClient client, ExportTraceServiceRequest request)
    {
        using var content = new ByteArrayContent(request.ToByteArray());
        content.Headers.ContentType = new MediaTypeHeaderValue("application/x-protobuf");
        using var response = await client.PostAsync("/v1/traces", content);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        return ExportTraceServiceResponse.Parser.ParseFrom(bytes);
    }

    private static async Task<JsonElement> GetSummaryAsync(HttpClient client)
    {
        var from = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddHours(-1).ToString("O"));
        var to = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddHours(1).ToString("O"));
        var response = await client.GetAsync($"/usage/summary?fromUtc={from}&toUtc={to}");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static ulong ToUnixNanoseconds(DateTimeOffset timestamp) =>
        (ulong)(timestamp.ToUnixTimeMilliseconds() * 1_000_000);

    private static KeyValue StringAttribute(string key, string value) =>
        new()
        {
            Key = key,
            Value = new AnyValue { StringValue = value }
        };

    private static KeyValue IntAttribute(string key, long value) =>
        new()
        {
            Key = key,
            Value = new AnyValue { IntValue = value }
        };
}
