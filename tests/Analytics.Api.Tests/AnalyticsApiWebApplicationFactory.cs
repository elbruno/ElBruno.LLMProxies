using Analytics.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Analytics.Api.Tests;

public sealed class AnalyticsApiWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath;
    private readonly IReadOnlyDictionary<string, string?> _configurationOverrides;

    private AnalyticsApiWebApplicationFactory(IReadOnlyDictionary<string, string?>? configurationOverrides)
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "App_Data");
        Directory.CreateDirectory(directory);
        _dbPath = Path.Combine(directory, $"analytics-api-tests-{Guid.NewGuid():N}.db");
        _configurationOverrides = configurationOverrides ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
    }

    public static AnalyticsApiWebApplicationFactory Create(IReadOnlyDictionary<string, string?>? configurationOverrides = null) =>
        new(configurationOverrides);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting(WebHostDefaults.ApplicationKey, Guid.NewGuid().ToString("N"));
        builder.UseSetting("UsageTelemetry:DatabasePath", _dbPath);
        builder.UseSetting("UsageTelemetry:PricingRefresh:Enabled", "false");

        foreach (var overrideEntry in _configurationOverrides)
        {
            builder.UseSetting(overrideEntry.Key, overrideEntry.Value);
        }

        builder.ConfigureAppConfiguration((_, configurationBuilder) =>
        {
            var settings = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["UsageTelemetry:DatabasePath"] = _dbPath,
                ["UsageTelemetry:PricingRefresh:Enabled"] = "false"
            };

            foreach (var overrideEntry in _configurationOverrides)
            {
                settings[overrideEntry.Key] = overrideEntry.Value;
            }

            configurationBuilder.AddInMemoryCollection(settings);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        DeleteSqliteFiles(_dbPath);
    }

    private static void DeleteSqliteFiles(string dbPath)
    {
        TryDelete(dbPath);
        TryDelete($"{dbPath}-wal");
        TryDelete($"{dbPath}-shm");
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Best effort cleanup for test db files.
        }
    }
}
