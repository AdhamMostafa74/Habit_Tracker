using Microsoft.Extensions.Logging;

namespace Habit_Tracker.Infrastructure.Persistence.Seeding;

public sealed class DatabaseSeederRunner(
    IEnumerable<IDataSeeder> seeders,
    ILogger<DatabaseSeederRunner> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        foreach (var seeder in seeders.OrderBy(s => s.Order))
        {
            logger.LogInformation("Running seeder {SeederName}...", seeder.GetType().Name);
            await seeder.SeedAsync(cancellationToken);
        }
    }
}

