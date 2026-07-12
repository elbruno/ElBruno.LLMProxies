using Microsoft.EntityFrameworkCore;

namespace Analytics.Api.Persistence;

public sealed class AnalyticsDbInitializer(AnalyticsDbContext dbContext)
{
    public Task InitializeAsync(CancellationToken cancellationToken) =>
        dbContext.Database.MigrateAsync(cancellationToken);
}
