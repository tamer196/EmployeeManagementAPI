using EmployeeManagement.DataAccess.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EmployeeManagement.DataAccess.Seed;

public sealed class DatabaseInitializer(ApplicationDbContext db, ILogger<DatabaseInitializer> logger)
{
    /// <summary>Applies pending migrations (retrying while the database is still starting) and optionally seeds.</summary>
    public async Task InitializeAsync(bool migrate, bool seedSampleData, int maxAttempts, CancellationToken cancellationToken)
    {
        if (migrate)
        {
            await WithRetryAsync(
                async () =>
                {
                    await db.Database.MigrateAsync(cancellationToken);
                    logger.LogInformation("Database migrations applied");
                },
                maxAttempts,
                cancellationToken);
        }

        if (seedSampleData)
        {
            var inserted = await SampleDataSeeder.SeedAsync(db, cancellationToken);
            logger.LogInformation(inserted ? "Sample data inserted" : "Sample data already present, nothing to seed");
        }
    }

    private async Task WithRetryAsync(Func<Task> action, int maxAttempts, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await action();
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts && !cancellationToken.IsCancellationRequested)
            {
                var delay = TimeSpan.FromSeconds(Math.Min(30, Math.Pow(2, attempt)));
                logger.LogWarning(ex, "Database not ready (attempt {Attempt} of {Max}), retrying in {Delay}s", attempt, maxAttempts, delay.TotalSeconds);
                await Task.Delay(delay, cancellationToken);
            }
        }
    }
}
