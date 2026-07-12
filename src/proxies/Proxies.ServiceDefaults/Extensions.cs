using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Proxies.ServiceDefaults;

namespace Microsoft.Extensions.Hosting;

// =============================================================================
//  ProxiesServiceDefaultsExtensions
//
//  Single call — builder.AddProxiesServiceDefaults() — gives every proxy and
//  the Blazor test app:
//
//    • OpenTelemetry traces  (ASP.NET Core + HttpClient + custom LLM spans)
//    • OpenTelemetry metrics (ASP.NET Core + HttpClient + .NET Runtime)
//    • OpenTelemetry logs    (structured, formatted)
//    • OTLP export           (Aspire dashboard, and optional direct analytics traces path)
//    • Health check service  (Aspire reads /health for the Resources tab)
//
//  DELIBERATELY NOT included:
//    • Service discovery — proxies use fixed ports; Aspire injects URLs as env vars
//    • Resilience handler — each proxy configures its own 5-min LLM timeout
//      (AddStandardResilienceHandler with its 30-s default would kill long calls)
// =============================================================================

public static class ProxiesServiceDefaultsExtensions
{
    public static TBuilder AddProxiesServiceDefaults<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        builder.ConfigureProxiesOpenTelemetry();

        // Register the health-check service so Aspire can probe /health.
        // Note: each proxy already maps its own /health endpoint with custom JSON —
        // we only add the underlying service here, not the framework /healthz path.
        builder.Services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

        return builder;
    }

    static TBuilder ConfigureProxiesOpenTelemetry<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        var dashboardOtlpEndpoint = builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];
        var hasDashboardExporter = !string.IsNullOrWhiteSpace(dashboardOtlpEndpoint);

        var analyticsOtlpEndpoint = builder.Configuration["ANALYTICS_OTLP_HTTP_ENDPOINT"];
        var hasAnalyticsExporter = !string.IsNullOrWhiteSpace(analyticsOtlpEndpoint);
        var analyticsTracesEndpoint = hasAnalyticsExporter
            ? ResolveAnalyticsOtlpTracesEndpoint(analyticsOtlpEndpoint!)
            : null;

        // Structured logs → Aspire dashboard "Console" and "Structured" tabs.
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true; // values substituted into {placeholders}
            logging.IncludeScopes           = true;

            if (hasDashboardExporter)
            {
                logging.AddOtlpExporter();
            }
        });

        builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()  // request counters + durations
                    .AddHttpClientInstrumentation()  // upstream call durations (→ Ollama/Azure/SDK)
                    .AddRuntimeInstrumentation()     // GC, thread pool, heap — Aspire Metrics tab
                    .AddMeter(LlmActivity.MeterName);

                if (hasDashboardExporter)
                {
                    metrics.AddOtlpExporter();
                }
            })
            .WithTracing(tracing =>
            {
                tracing
                    // ApplicationName = the proxy's assembly name (OllamaProxy, FoundryProxy, …).
                    // This registers the proxy's own ActivitySource so any custom spans it
                    // creates are captured.
                    .AddSource(builder.Environment.ApplicationName)
                    // Shared LLM span source — all three proxies emit spans into this source.
                    // The llm.proxy tag distinguishes them in the Aspire Traces view.
                    .AddSource(LlmActivity.SourceName)
                    .AddAspNetCoreInstrumentation(opt =>
                    {
                        // Exclude health probes and root pings — they add noise.
                        opt.Filter = ctx =>
                            !ctx.Request.Path.StartsWithSegments("/health")
                            && !ctx.Request.Path.StartsWithSegments("/v1/traces")
                            && ctx.Request.Path != "/";
                    })
                    .AddHttpClientInstrumentation(); // one span per upstream HTTP call

                // Dashboard traces exporter (Aspire-injected OTLP settings).
                if (hasDashboardExporter)
                {
                    tracing.AddOtlpExporter();
                }

                // Optional direct analytics OTLP traces export (used by lite mode, no collector).
                // Keep this traces-only so logs/metrics continue to flow exclusively to dashboard.
                if (analyticsTracesEndpoint is not null)
                {
                tracing.AddOtlpExporter(options =>
                {
                    options.Endpoint = analyticsTracesEndpoint;
                    options.Protocol = OtlpExportProtocol.HttpProtobuf;
                });
                }
            });

        return builder;
    }

    static Uri ResolveAnalyticsOtlpTracesEndpoint(string configuredEndpoint)
    {
        if (!Uri.TryCreate(configuredEndpoint, UriKind.Absolute, out var parsed))
            throw new InvalidOperationException(
                $"Invalid ANALYTICS_OTLP_HTTP_ENDPOINT '{configuredEndpoint}'. Expected an absolute http/https URL.");

        if (parsed.AbsolutePath.EndsWith("/v1/traces", StringComparison.OrdinalIgnoreCase))
            return parsed;

        var uriBuilder = new UriBuilder(parsed);
        var pathWithoutTrailingSlash = uriBuilder.Path.TrimEnd('/');
        uriBuilder.Path = $"{pathWithoutTrailingSlash}/v1/traces";
        return uriBuilder.Uri;
    }
}
