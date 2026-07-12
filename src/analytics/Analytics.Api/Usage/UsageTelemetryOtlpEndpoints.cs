using Analytics.Api.Persistence;
using Google.Protobuf;
using OpenTelemetry.Proto.Collector.Trace.V1;
using Microsoft.Extensions.Options;

namespace Analytics.Api.Usage;

public static class UsageTelemetryOtlpEndpoints
{
    public static IEndpointRouteBuilder MapUsageTelemetryOtlpEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/v1/traces", async Task<IResult> (
            HttpRequest request,
            IUsageTelemetryStore store,
            IOptions<UsageTelemetryOptions> options,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
        {
            var logger = loggerFactory.CreateLogger("UsageTelemetryOtlpIngestion");
            if (!HasSupportedProtobufContentType(request.ContentType))
            {
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            }

            ExportTraceServiceRequest exportRequest;
            try
            {
                using var buffer = new MemoryStream();
                await request.Body.CopyToAsync(buffer, cancellationToken);
                buffer.Position = 0;
                exportRequest = ExportTraceServiceRequest.Parser.ParseFrom(buffer);
            }
            catch (InvalidProtocolBufferException ex)
            {
                logger.LogWarning(ex, "Rejected OTLP traces payload because protobuf parsing failed.");
                return Results.BadRequest(new { error = "Invalid OTLP protobuf payload." });
            }

            var mapped = UsageTelemetryOtlpMapper.MapToUsageRecords(exportRequest.ResourceSpans);
            var accepted = 0;
            var duplicates = 0;
            var rejected = mapped.RejectedSpanCount;

            foreach (var record in mapped.Records)
            {
                try
                {
                    var result = await store.IngestAsync(record, cancellationToken);
                    if (result.Duplicate)
                    {
                        duplicates++;
                    }
                    else
                    {
                        accepted++;
                    }
                }
                catch (ArgumentException ex)
                {
                    rejected++;
                    logger.LogWarning(ex, "Rejected OTLP span during telemetry store validation.");
                }
            }

            var retentionDeletedRows = await store.ApplyRetentionPolicyAsync(
                options.Value.Retention.ToPolicy(),
                DateTimeOffset.UtcNow,
                cancellationToken);

            logger.LogInformation(
                "OTLP traces ingestion processed. Accepted={Accepted} Duplicate={Duplicate} Rejected={Rejected} Ignored={Ignored} RetentionDeletedRows={RetentionDeletedRows}",
                accepted,
                duplicates,
                rejected,
                mapped.IgnoredSpanCount,
                retentionDeletedRows);

            var response = new ExportTraceServiceResponse();
            if (rejected > 0 || mapped.IgnoredSpanCount > 0)
            {
                response.PartialSuccess = new ExportTracePartialSuccess
                {
                    RejectedSpans = rejected,
                    ErrorMessage = BuildPartialSuccessMessage(rejected, mapped.IgnoredSpanCount, mapped.Errors)
                };
            }

            return Results.Bytes(response.ToByteArray(), "application/x-protobuf");
        });

        return app;
    }

    private static bool HasSupportedProtobufContentType(string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType))
        {
            return false;
        }

        return contentType.Contains("application/x-protobuf", StringComparison.OrdinalIgnoreCase)
               || contentType.Contains("application/protobuf", StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildPartialSuccessMessage(
        int rejected,
        int ignored,
        IReadOnlyList<string> errors)
    {
        var summarizedErrors = errors
            .Distinct(StringComparer.Ordinal)
            .Take(3)
            .ToList();

        var message = $"rejected={rejected}; ignored={ignored}";
        if (summarizedErrors.Count > 0)
        {
            message += $"; errors={string.Join(" | ", summarizedErrors)}";
        }

        return message;
    }
}
