using Xunit;

namespace AppHost.Tests;

public sealed class AppHostWiringTests
{
    [Fact]
    public void AppHostProject_ReferencesProxyAndAnalyticsProjects()
    {
        Assert.Equal("OllamaProxy", typeof(Projects.OllamaProxy).Name);
        Assert.Equal("FoundryProxy", typeof(Projects.FoundryProxy).Name);
        Assert.Equal("FoundryLocalProxy", typeof(Projects.FoundryLocalProxy).Name);
        Assert.Equal("Analytics_Api", typeof(Projects.Analytics_Api).Name);
        Assert.Equal("Analytics_Web", typeof(Projects.Analytics_Web).Name);
    }

    [Fact]
    public void CollectorConfig_DefinesTraceFanOutToDashboardAndAnalyticsApi()
    {
        var configPath = Path.Combine(GetRepositoryRoot(), "infra", "otel-collector", "collector-config.v1.yaml");
        var content = File.ReadAllText(configPath);

        Assert.Contains("otlp/aspire_dashboard", content);
        Assert.Contains("otlphttp/analytics_api", content);
        Assert.Contains("traces:", content);
        Assert.Contains("metrics:", content);
        Assert.Contains("logs:", content);
        Assert.Contains("endpoint: ${env:OTEL_EXPORTER_OTLP_ENDPOINT}", content);
        Assert.Contains("x-otlp-api-key: ${env:ASPIRE_DASHBOARD_OTLP_API_KEY}", content);
        Assert.DoesNotContain("host.docker.internal", content);
        Assert.DoesNotContain("18889", content);
    }

    [Fact]
    public void AppHostSource_DefaultsToLiteTelemetryMode()
    {
        var appHostSourcePath = Path.Combine(GetRepositoryRoot(), "src", "AppHost", "AppHost.cs");
        var source = File.ReadAllText(appHostSourcePath);

        Assert.Contains("Parameters:TelemetryMode", source);
        Assert.Contains("?? \"lite\"", source);
        Assert.Contains("useCollector", source);
        Assert.Contains("if (useCollector)", source);
    }

    [Fact]
    public void AppHostSource_WiresLiteModeProxiesToAnalyticsOtlpEndpoint()
    {
        var appHostSourcePath = Path.Combine(GetRepositoryRoot(), "src", "AppHost", "AppHost.cs");
        var source = File.ReadAllText(appHostSourcePath);

        var analyticsEndpointWiring = "WithEnvironment(\"ANALYTICS_OTLP_HTTP_ENDPOINT\", analyticsApi.GetEndpoint(\"http\"))";
        Assert.Equal(4, CountOccurrences(source, analyticsEndpointWiring));
        Assert.Contains(".WaitFor(analyticsApi);", source);
    }

    [Fact]
    public void AppHostSource_StillSupportsFullCollectorWiring()
    {
        var appHostSourcePath = Path.Combine(GetRepositoryRoot(), "src", "AppHost", "AppHost.cs");
        var source = File.ReadAllText(appHostSourcePath);

        Assert.Contains("AddContainer(\"otel-collector\"", source);
        Assert.Contains("collector-config.v1.yaml", source);
        Assert.Contains("OTEL_EXPORTER_OTLP_ENDPOINT", source);
        Assert.Contains("OTEL_EXPORTER_OTLP_PROTOCOL", source);
        Assert.Contains("WithOtlpExporter(OtlpProtocol.Grpc)", source);
        Assert.Contains("AppHost:OtlpApiKey", source);
        Assert.Contains("ANALYTICS_OTLP_HTTP_ENDPOINT", source);
        Assert.DoesNotContain("host.docker.internal", source);
        Assert.DoesNotContain("18889", source);
    }

    [Fact]
    public void ServiceDefaults_ExcludeAnalyticsOtlpIngestionFromAspNetCoreTracing()
    {
        var extensionsPath = Path.Combine(
            GetRepositoryRoot(),
            "src",
            "proxies",
            "Proxies.ServiceDefaults",
            "Extensions.cs");
        var source = File.ReadAllText(extensionsPath);

        Assert.Contains("StartsWithSegments(\"/v1/traces\")", source);
        Assert.Contains("ANALYTICS_OTLP_HTTP_ENDPOINT", source);
        Assert.Contains("ResolveAnalyticsOtlpTracesEndpoint", source);
        Assert.Contains("OtlpExportProtocol.HttpProtobuf", source);
    }

    static int CountOccurrences(string source, string value)
    {
        var count = 0;
        var offset = 0;
        while (true)
        {
            var foundAt = source.IndexOf(value, offset, StringComparison.Ordinal);
            if (foundAt < 0)
                break;

            count++;
            offset = foundAt + value.Length;
        }

        return count;
    }

    private static string GetRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "ElBruno.LLMProxies.slnx")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException("Could not locate repository root from test output directory.");
    }
}
