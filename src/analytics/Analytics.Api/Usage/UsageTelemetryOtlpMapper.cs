using System.Globalization;
using Analytics.Api.Persistence;
using OpenTelemetry.Proto.Common.V1;
using OpenTelemetry.Proto.Resource.V1;
using OpenTelemetry.Proto.Trace.V1;

namespace Analytics.Api.Usage;

public sealed record UsageTelemetryOtlpMapResult(
    IReadOnlyList<UsageTelemetryEventRecord> Records,
    int RejectedSpanCount,
    int IgnoredSpanCount,
    IReadOnlyList<string> Errors);

public static class UsageTelemetryOtlpMapper
{
    public static UsageTelemetryOtlpMapResult MapToUsageRecords(IReadOnlyList<ResourceSpans> resourceSpans)
    {
        var records = new List<UsageTelemetryEventRecord>();
        var errors = new List<string>();
        var rejected = 0;
        var ignored = 0;

        foreach (var resourceSpan in resourceSpans)
        {
            var resourceAttributes = ToAttributeMap(resourceSpan.Resource);
            foreach (var scopeSpan in resourceSpan.ScopeSpans)
            {
                foreach (var span in scopeSpan.Spans)
                {
                    if (span.EndTimeUnixNano == 0)
                    {
                        continue;
                    }

                    if (span.Kind is not (Span.Types.SpanKind.Client or Span.Types.SpanKind.Server))
                    {
                        continue;
                    }

                    var attributes = MergeAttributes(resourceAttributes, span.Attributes);
                    if (!LooksLikeGenAiSpan(attributes))
                    {
                        continue;
                    }

                    var inputTokens = TryGetLong(attributes, "gen_ai.usage.input_tokens");
                    var outputTokens = TryGetLong(attributes, "gen_ai.usage.output_tokens");
                    var totalTokens = TryGetLong(attributes, "gen_ai.usage.total_tokens");

                    if (inputTokens is null && outputTokens is null && totalTokens is null)
                    {
                        ignored++;
                        continue;
                    }

                    if (inputTokens is < 0 || outputTokens is < 0 || totalTokens is < 0)
                    {
                        rejected++;
                        errors.Add("gen_ai usage tokens cannot be negative.");
                        continue;
                    }

                    var traceId = ToLowerHex(span.TraceId, expectedLength: 16);
                    var spanId = ToLowerHex(span.SpanId, expectedLength: 8);
                    if (traceId is null || spanId is null)
                    {
                        rejected++;
                        errors.Add("span is missing a valid trace/span identity.");
                        continue;
                    }

                    var proxy = TryGetString(attributes, "llm.proxy")
                        ?? TryGetString(attributes, "service.name");
                    var provider = NormalizeProvider(
                        TryGetString(attributes, "gen_ai.system"),
                        proxy);
                    var requestModel = TryGetString(attributes, "gen_ai.request.model")
                        ?? TryGetString(attributes, "gen_ai.response.model");
                    var responseModel = TryGetString(attributes, "gen_ai.response.model");
                    var operation = TryGetString(attributes, "gen_ai.operation.name") ?? "chat";
                    var statusCode = TryGetInt(attributes, "http.response.status_code")
                        ?? TryGetInt(attributes, "http.status_code");

                    if (string.IsNullOrWhiteSpace(proxy) ||
                        string.IsNullOrWhiteSpace(provider) ||
                        string.IsNullOrWhiteSpace(requestModel))
                    {
                        rejected++;
                        errors.Add("span is missing llm proxy/provider/model metadata.");
                        continue;
                    }

                    var occurredAtUtc = DateTimeOffset.FromUnixTimeMilliseconds((long)(span.EndTimeUnixNano / 1_000_000));
                    var computedTotal = totalTokens ?? ((inputTokens ?? 0L) + (outputTokens ?? 0L));
                    var succeeded = span.Status?.Code != Status.Types.StatusCode.Error
                        && (statusCode is null || statusCode < 400);

                    records.Add(new UsageTelemetryEventRecord(
                        IdempotencyKey: $"otlp:{traceId}:{spanId}",
                        OccurredAtUtc: occurredAtUtc,
                        Proxy: proxy,
                        Provider: provider,
                        RequestModel: requestModel,
                        ResponseModel: responseModel,
                        TraceId: traceId,
                        SpanId: spanId,
                        Operation: operation,
                        StatusCode: statusCode,
                        Succeeded: succeeded,
                        InputTokens: inputTokens,
                        OutputTokens: outputTokens,
                        TotalTokens: computedTotal));
                }
            }
        }

        return new UsageTelemetryOtlpMapResult(records, rejected, ignored, errors);
    }

    private static Dictionary<string, AnyValue> ToAttributeMap(Resource? resource)
    {
        var map = new Dictionary<string, AnyValue>(StringComparer.Ordinal);
        if (resource is null)
        {
            return map;
        }

        foreach (var attribute in resource.Attributes)
        {
            if (!string.IsNullOrWhiteSpace(attribute.Key))
            {
                map[attribute.Key] = attribute.Value;
            }
        }

        return map;
    }

    private static Dictionary<string, AnyValue> MergeAttributes(
        IReadOnlyDictionary<string, AnyValue> resourceAttributes,
        IEnumerable<KeyValue> spanAttributes)
    {
        var merged = new Dictionary<string, AnyValue>(resourceAttributes, StringComparer.Ordinal);
        foreach (var attribute in spanAttributes)
        {
            if (!string.IsNullOrWhiteSpace(attribute.Key))
            {
                merged[attribute.Key] = attribute.Value;
            }
        }

        return merged;
    }

    private static bool LooksLikeGenAiSpan(IReadOnlyDictionary<string, AnyValue> attributes) =>
        attributes.ContainsKey("gen_ai.system")
        || attributes.ContainsKey("gen_ai.operation.name")
        || attributes.ContainsKey("llm.proxy");

    private static string? NormalizeProvider(string? provider, string? proxy)
    {
        if (!string.IsNullOrWhiteSpace(provider))
        {
            return provider.Trim().ToLowerInvariant();
        }

        if (string.IsNullOrWhiteSpace(proxy))
        {
            return null;
        }

        return proxy.Trim() switch
        {
            "FoundryProxy" => "azure_openai",
            "FoundryLocalProxy" => "foundry_local",
            "OllamaProxy" => "ollama",
            _ => null
        };
    }

    private static string? ToLowerHex(Google.Protobuf.ByteString bytes, int expectedLength)
    {
        if (bytes.Length != expectedLength)
        {
            return null;
        }

        return Convert.ToHexString(bytes.Span).ToLowerInvariant();
    }

    private static string? TryGetString(IReadOnlyDictionary<string, AnyValue> attributes, string key)
    {
        if (!attributes.TryGetValue(key, out var value))
        {
            return null;
        }

        return value.ValueCase switch
        {
            AnyValue.ValueOneofCase.StringValue => value.StringValue,
            AnyValue.ValueOneofCase.IntValue => value.IntValue.ToString(CultureInfo.InvariantCulture),
            AnyValue.ValueOneofCase.BoolValue => value.BoolValue.ToString(),
            AnyValue.ValueOneofCase.DoubleValue => value.DoubleValue.ToString(CultureInfo.InvariantCulture),
            _ => null
        };
    }

    private static long? TryGetLong(IReadOnlyDictionary<string, AnyValue> attributes, string key)
    {
        if (!attributes.TryGetValue(key, out var value))
        {
            return null;
        }

        return value.ValueCase switch
        {
            AnyValue.ValueOneofCase.IntValue => value.IntValue,
            AnyValue.ValueOneofCase.DoubleValue => (long)value.DoubleValue,
            AnyValue.ValueOneofCase.StringValue when long.TryParse(
                value.StringValue,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var parsed) => parsed,
            _ => null
        };
    }

    private static int? TryGetInt(IReadOnlyDictionary<string, AnyValue> attributes, string key)
    {
        var longValue = TryGetLong(attributes, key);
        if (!longValue.HasValue || longValue.Value is < int.MinValue or > int.MaxValue)
        {
            return null;
        }

        return (int)longValue.Value;
    }
}
