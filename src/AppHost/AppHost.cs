var builder = DistributedApplication.CreateBuilder(args);
var collectorImage = builder.Configuration["Parameters:CollectorImage"] ?? "otel/opentelemetry-collector-contrib";
var collectorTag = builder.Configuration["Parameters:CollectorTag"] ?? "0.105.0";
var dashboardOtlpApiKey = builder.Configuration["AppHost:OtlpApiKey"] ?? string.Empty;

var otelCollector = builder.AddContainer("otel-collector", collectorImage, collectorTag)
    .WithBindMount(@"..\..\infra\otel-collector\collector-config.v1.yaml", "/etc/otelcol-contrib/collector-config.v1.yaml", isReadOnly: true)
    .WithArgs("--config=/etc/otelcol-contrib/collector-config.v1.yaml")
    .WithEndpoint(targetPort: 4317, name: "otlp-grpc", scheme: "tcp")
    .WithHttpEndpoint(targetPort: 4318, name: "otlp-http")
    .WithOtlpExporter(OtlpProtocol.Grpc)
    .WithEnvironment("ASPIRE_DASHBOARD_OTLP_API_KEY", dashboardOtlpApiKey);

var ollamaProxy = builder.AddProject<Projects.OllamaProxy>("ollama-proxy")
    .WithHttpEndpoint(port: 5099, name: "http")
    .WithReference(otelCollector.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", otelCollector.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
    .WaitFor(otelCollector);

var foundryProxy = builder.AddProject<Projects.FoundryProxy>("foundry-proxy")
    .WithHttpEndpoint(port: 5100, name: "http")
    .WithReference(otelCollector.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", otelCollector.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
    .WaitFor(otelCollector);

var foundryLocalProxy = builder.AddProject<Projects.FoundryLocalProxy>("foundry-local-proxy")
    .WithHttpEndpoint(port: 5101, name: "http")
    .WithReference(otelCollector.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", otelCollector.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
    .WaitFor(otelCollector);

var analyticsApi = builder.AddProject<Projects.Analytics_Api>("analytics-api")
    .WithHttpEndpoint(port: 5110, name: "http")
    .WithReference(otelCollector.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", otelCollector.GetEndpoint("otlp-http"))
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
    .WaitFor(otelCollector);

otelCollector.WithEnvironment("ANALYTICS_OTLP_HTTP_ENDPOINT", analyticsApi.GetEndpoint("http"));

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
