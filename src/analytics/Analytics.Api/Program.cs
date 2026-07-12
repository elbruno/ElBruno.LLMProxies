using Analytics.Api.Persistence;
using Analytics.Api.Usage;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddProxiesServiceDefaults();
builder.Services.AddOpenApi();

builder.Services
    .AddOptions<UsageTelemetryOptions>()
    .Bind(builder.Configuration.GetSection(UsageTelemetryOptions.SectionName));

var usageOptions = builder.Configuration.GetSection(UsageTelemetryOptions.SectionName).Get<UsageTelemetryOptions>() ?? new();
var configuredDatabasePath = string.IsNullOrWhiteSpace(usageOptions.DatabasePath)
    ? UsageTelemetryOptions.DefaultDatabasePath
    : usageOptions.DatabasePath;
var resolvedDatabasePath = Path.IsPathRooted(configuredDatabasePath)
    ? configuredDatabasePath
    : Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, configuredDatabasePath));
var databaseDirectory = Path.GetDirectoryName(resolvedDatabasePath);
if (!string.IsNullOrWhiteSpace(databaseDirectory))
{
    Directory.CreateDirectory(databaseDirectory);
}

var sqliteConnectionString = $"Data Source={resolvedDatabasePath}";

builder.Services.AddDbContext<AnalyticsDbContext>((_, options) =>
{
    options.UseSqlite(sqliteConnectionString);
});

builder.Services.AddScoped<IUsageTelemetryStore, UsageTelemetryStore>();
builder.Services.AddScoped<IUsagePricingCatalogStore, UsagePricingCatalogStore>();
builder.Services.AddSingleton<IUsageCostEstimator, UsageCostEstimator>();
builder.Services.AddScoped<IUsagePricingRefreshService, UsagePricingRefreshService>();
builder.Services.AddScoped<AnalyticsDbInitializer>();
builder.Services.AddHostedService<UsagePricingRefreshHostedService>();

builder.Services.AddHttpClient("azure-retail-prices", client =>
{
    client.BaseAddress = new Uri("https://prices.azure.com");
    client.Timeout = TimeSpan.FromMinutes(2);
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<AnalyticsDbInitializer>();
    await initializer.InitializeAsync(CancellationToken.None);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapUsageEndpoints();
app.MapUsageTelemetryOtlpEndpoints();

app.MapGet("/", () => Results.Ok(new
{
    service = "analytics-api",
    status = "ok",
    summaryEndpoint = "/usage/summary"
}));

app.MapGet("/health", () => Results.Ok(new
{
    service = "analytics-api",
    status = "ok",
    databasePath = configuredDatabasePath,
    resolvedDatabasePath
}));

app.Run();

public partial class Program;
