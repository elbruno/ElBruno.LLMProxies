var builder = DistributedApplication.CreateBuilder(args);
var telemetryMode = builder.Configuration["Parameters:TelemetryMode"] ?? "lite";
var useCollector = string.Equals(telemetryMode, "full", StringComparison.OrdinalIgnoreCase);
var collectorImage = builder.Configuration["Parameters:CollectorImage"] ?? "otel/opentelemetry-collector-contrib";
var collectorTag = builder.Configuration["Parameters:CollectorTag"] ?? "0.105.0";
var dashboardOtlpApiKey = builder.Configuration["AppHost:OtlpApiKey"] ?? string.Empty;

var otelCollector = useCollector
    ? builder.AddContainer("otel-collector", collectorImage, collectorTag)
        .WithBindMount(@"..\..\infra\otel-collector\collector-config.v1.yaml", "/etc/otelcol-contrib/collector-config.v1.yaml", isReadOnly: true)
        .WithArgs("--config=/etc/otelcol-contrib/collector-config.v1.yaml")
        .WithEndpoint(targetPort: 4317, name: "otlp-grpc", scheme: "tcp")
        .WithHttpEndpoint(targetPort: 4318, name: "otlp-http")
        .WithOtlpExporter(OtlpProtocol.Grpc)
        .WithEnvironment("ASPIRE_DASHBOARD_OTLP_API_KEY", dashboardOtlpApiKey)
    : null;

var analyticsApi = builder.AddProject<Projects.Analytics_Api>("analytics-api")
    .WithHttpEndpoint(port: 5110, name: "http");
if (useCollector)
{
    analyticsApi
        .WithReference(otelCollector!.GetEndpoint("otlp-http"))
        .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", otelCollector!.GetEndpoint("otlp-http"))
        .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
        .WaitFor(otelCollector!);

    otelCollector!.WithEnvironment("ANALYTICS_OTLP_HTTP_ENDPOINT", analyticsApi.GetEndpoint("http"));
}
var analyticsOtlpHttpEndpoint = analyticsApi.GetEndpoint("http");

var ollamaProxy = builder.AddProject<Projects.OllamaProxy>("ollama-proxy")
    .WithHttpEndpoint(port: 5099, name: "http");
if (useCollector)
{
    ollamaProxy
        .WithReference(otelCollector!.GetEndpoint("otlp-http"))
        .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", otelCollector!.GetEndpoint("otlp-http"))
        .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
        .WaitFor(otelCollector!);
}
else
{
    ollamaProxy
        .WithReference(analyticsOtlpHttpEndpoint)
        .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", analyticsOtlpHttpEndpoint)
        .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
        .WaitFor(analyticsApi);
}

var foundryProxy = builder.AddProject<Projects.FoundryProxy>("foundry-proxy")
    .WithHttpEndpoint(port: 5100, name: "http");
if (useCollector)
{
    foundryProxy
        .WithReference(otelCollector!.GetEndpoint("otlp-http"))
        .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", otelCollector!.GetEndpoint("otlp-http"))
        .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
        .WaitFor(otelCollector!);
}
else
{
    foundryProxy
        .WithReference(analyticsOtlpHttpEndpoint)
        .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", analyticsOtlpHttpEndpoint)
        .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
        .WaitFor(analyticsApi);
}

var foundryLocalProxy = builder.AddProject<Projects.FoundryLocalProxy>("foundry-local-proxy")
    .WithHttpEndpoint(port: 5101, name: "http");
if (useCollector)
{
    foundryLocalProxy
        .WithReference(otelCollector!.GetEndpoint("otlp-http"))
        .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", otelCollector!.GetEndpoint("otlp-http"))
        .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
        .WaitFor(otelCollector!);
}
else
{
    foundryLocalProxy
        .WithReference(analyticsOtlpHttpEndpoint)
        .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", analyticsOtlpHttpEndpoint)
        .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
        .WaitFor(analyticsApi);
}

var analyticsWeb = builder.AddProject<Projects.Analytics_Web>("analytics-web")
    .WithHttpEndpoint(port: 5103, name: "http")
    .WithEnvironment("TelemetryApi__BaseUrl", analyticsApi.GetEndpoint("http"))
    .WaitFor(analyticsApi);

builder.AddProject<Projects.ProxiesTestApp>("proxies-test-app")
    .WithEnvironment("ProxyUrls__Ollama", ollamaProxy.GetEndpoint("http"))
    .WithEnvironment("ProxyUrls__Foundry", foundryProxy.GetEndpoint("http"))
    .WithEnvironment("ProxyUrls__FoundryLocal", foundryLocalProxy.GetEndpoint("http"))
    .WaitFor(ollamaProxy)
    .WaitFor(foundryProxy)
    .WaitFor(foundryLocalProxy);

analyticsWeb.WaitFor(ollamaProxy)
    .WaitFor(foundryProxy)
    .WaitFor(foundryLocalProxy);

builder.Build().Run();
