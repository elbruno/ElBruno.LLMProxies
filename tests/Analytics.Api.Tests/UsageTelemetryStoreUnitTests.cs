using Analytics.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Analytics.Api.Tests;

public sealed class UsageTelemetryStoreUnitTests
{
    [Fact]
    public void Validator_RejectsInvalidPayload()
    {
        var record = new UsageTelemetryEventRecord(
            IdempotencyKey: "",
            OccurredAtUtc: DateTimeOffset.UtcNow,
            Proxy: "foundry",
            Provider: "azure_openai",
            RequestModel: "gpt-5-mini",
            ResponseModel: null,
            TraceId: null,
            SpanId: null,
            Operation: "chat",
            StatusCode: 200,
            Succeeded: true,
            InputTokens: 1,
            OutputTokens: 1,
            TotalTokens: 2);

        Assert.Throws<ArgumentException>(() => UsageTelemetryValidator.Validate(record));
    }

    [Fact]
    public void Validator_CanonicalizesRequestAndResponseModelIdentifiers()
    {
        var record = CreateRecord("canonical-models") with
        {
            RequestModel = " GPT4O_0806 ",
            ResponseModel = "GPT 4O 2024 08 06"
        };

        var validated = UsageTelemetryValidator.Validate(record);

        Assert.Equal("gpt-4o-0806", validated.RequestModel);
        Assert.Equal("gpt-4o-2024-08-06", validated.ResponseModel);
    }

    [Fact]
    public async Task IngestAsync_IsIdempotentByIdempotencyKey()
    {
        await using var fixture = await SqliteFixture.CreateAsync();
        var store = new UsageTelemetryStore(fixture.Context);
        var record = CreateRecord("dup-key");

        var first = await store.IngestAsync(record, CancellationToken.None);
        var second = await store.IngestAsync(record, CancellationToken.None);
        var summary = await store.GetSummaryAsync(
            DateTimeOffset.UtcNow.AddHours(-1),
            DateTimeOffset.UtcNow.AddHours(1),
            null,
            null,
            null,
            CancellationToken.None);

        Assert.True(first.Accepted);
        Assert.False(first.Duplicate);
        Assert.True(second.Accepted);
        Assert.True(second.Duplicate);
        Assert.Equal(1, summary.EventCount);
        Assert.Equal(34, summary.TotalTokens);
    }

    [Fact]
    public async Task GetEventsAsync_MatchesEquivalentAzureVersionFilter()
    {
        await using var fixture = await SqliteFixture.CreateAsync();
        var store = new UsageTelemetryStore(fixture.Context);
        var now = DateTimeOffset.UtcNow;
        await store.IngestAsync(
            CreateRecord("azure-version-filter", now) with
            {
                RequestModel = "gpt-4o",
                ResponseModel = "gpt-4o-2024-08-06"
            },
            CancellationToken.None);

        var events = await store.GetEventsAsync(
            now.AddMinutes(-1),
            now.AddMinutes(1),
            null,
            null,
            "GPT4O_0806",
            CancellationToken.None);

        var usageEvent = Assert.Single(events);
        Assert.Equal("gpt-4o-2024-08-06", usageEvent.Model);
    }

    [Fact]
    public async Task GetSummaryAsync_PreservesRequestedAndResponseModelWhenTheyDiffer()
    {
        await using var fixture = await SqliteFixture.CreateAsync();
        var store = new UsageTelemetryStore(fixture.Context);
        var now = DateTimeOffset.UtcNow;

        await store.IngestAsync(
            CreateRecord("model-remap", now) with
            {
                Proxy = "FoundryLocalProxy",
                Provider = "foundry_local",
                RequestModel = "qwen3.5",
                ResponseModel = "phi-4-mini-instruct-cuda-gpu:5"
            },
            CancellationToken.None);

        var summary = await store.GetSummaryAsync(
            now.AddMinutes(-1),
            now.AddMinutes(1),
            null,
            null,
            null,
            CancellationToken.None);

        var row = Assert.Single(summary.Rows);
        Assert.Equal("phi-4-mini-instruct-cuda-gpu:5", row.Model);
        Assert.Equal("qwen3.5", row.RequestModel);
        Assert.Equal("phi-4-mini-instruct-cuda-gpu:5", row.ResponseModel);
    }

    [Fact]
    public async Task PricingCatalogStore_CanonicalizesCardsAndMatchesEquivalentVersionFilter()
    {
        await using var fixture = await SqliteFixture.CreateAsync();
        var store = new UsagePricingCatalogStore(fixture.Context);
        var effectiveFrom = new DateTimeOffset(2024, 8, 6, 0, 0, 0, TimeSpan.Zero);

        await store.UpsertCardsAsync(
            [
                new UsagePricingCardUpsert(
                    Provider: "azure_openai",
                    Model: " GPT4O_0806 ",
                    Operation: "chat",
                    InputUsdPer1MToken: 1.0,
                    OutputUsdPer1MToken: 2.0,
                    EffectiveFromUtc: effectiveFrom,
                    EffectiveToUtc: null,
                    SourceType: "manual-override",
                    SourceReference: "test",
                    SourceMetadataJson: null,
                    IsOverride: true,
                    UpdatedBy: "tests",
                    UpdatedAtUtc: effectiveFrom)
            ],
            CancellationToken.None);

        var cards = await store.GetCardsAsync(
            "azure_openai",
            "gpt-4o-2024-08-06",
            CancellationToken.None);

        var card = Assert.Single(cards);
        Assert.Equal("gpt-4o-0806", card.Model);
    }

    [Fact]
    public async Task ApplyRetentionPolicy_RemovesOnlyExpiredRows()
    {
        await using var fixture = await SqliteFixture.CreateAsync();
        var store = new UsageTelemetryStore(fixture.Context);

        await store.IngestAsync(CreateRecord("old-row", DateTimeOffset.UtcNow.AddDays(-120)), CancellationToken.None);
        await store.IngestAsync(CreateRecord("new-row", DateTimeOffset.UtcNow.AddDays(-1)), CancellationToken.None);

        var deleted = await store.ApplyRetentionPolicyAsync(
            new UsageTelemetryRetentionPolicy(Enabled: true, RetentionDays: 90, MaxRowsPerRun: 100),
            DateTimeOffset.UtcNow,
            CancellationToken.None);
        var summary = await store.GetSummaryAsync(
            DateTimeOffset.UtcNow.AddDays(-180),
            DateTimeOffset.UtcNow,
            null,
            null,
            null,
            CancellationToken.None);

        Assert.Equal(1, deleted);
        Assert.Equal(1, summary.EventCount);
        Assert.Equal("new-row", summary.Rows.Single().Model);
    }

    private static UsageTelemetryEventRecord CreateRecord(string key, DateTimeOffset? occurredAtUtc = null) =>
        new(
            IdempotencyKey: key,
            OccurredAtUtc: occurredAtUtc ?? DateTimeOffset.UtcNow,
            Proxy: "foundry-proxy",
            Provider: "azure_openai",
            RequestModel: "gpt-5-mini",
            ResponseModel: key == "new-row" ? key : "gpt-5-mini",
            TraceId: "trace-1",
            SpanId: "span-1",
            Operation: "chat",
            StatusCode: 200,
            Succeeded: true,
            InputTokens: 21,
            OutputTokens: 13,
            TotalTokens: 34);

    private sealed class SqliteFixture : IAsyncDisposable
    {
        private readonly string _dbPath;

        private SqliteFixture(string dbPath, AnalyticsDbContext context)
        {
            _dbPath = dbPath;
            Context = context;
        }

        public AnalyticsDbContext Context { get; }

        public static async Task<SqliteFixture> CreateAsync()
        {
            var directory = Path.Combine(AppContext.BaseDirectory, "App_Data");
            Directory.CreateDirectory(directory);
            var dbPath = Path.Combine(directory, $"usage-store-tests-{Guid.NewGuid():N}.db");

            var options = new DbContextOptionsBuilder<AnalyticsDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            var context = new AnalyticsDbContext(options);
            await context.Database.MigrateAsync();
            return new SqliteFixture(dbPath, context);
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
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
}
