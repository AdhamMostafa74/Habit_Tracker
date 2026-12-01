using System.Text.Json;
using System.Text.Json.Serialization;
using Habit_Tracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Habit_Tracker.Infrastructure.Persistence.Seeding;

public sealed class HabitDataSeeder(
    AppDbContext dbContext,
    ILogger<HabitDataSeeder> logger) : IDataSeeder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public int Order => 1;

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await dbContext.Habits.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            logger.LogInformation("Habits table already contains data. Skipping JSON seed.");
            return;
        }

        var filePath = Path.Combine(
            AppContext.BaseDirectory,
            "Persistence",
            "Seeding",
            "Data",
            "habits.seed.json");

        if (!File.Exists(filePath))
        {
            logger.LogWarning("Seed file not found at {FilePath}. Skipping habit seeding.", filePath);
            return;
        }

        await using var stream = File.OpenRead(filePath);
        var seedItems = await JsonSerializer.DeserializeAsync<List<HabitSeedDto>>(
            stream,
            JsonOptions,
            cancellationToken);

        if (seedItems is null or { Count: 0 })
        {
            logger.LogWarning("Seed file {FilePath} contained no habit entries.", filePath);
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var habits = seedItems.Select(item => new Habit
        {
            Name = item.Name.Trim(),
            DailyGoal = item.DailyGoal,
            Unit = string.IsNullOrWhiteSpace(item.Unit) ? null : item.Unit.Trim(),
            IsActive = item.IsActive,
            Logs = item.Logs.Select(logDto =>
            {
                var log = new HabitLog
                {
                    Date = logDto.Date ?? today.AddDays(-(logDto.DaysAgo ?? 0))
                };
                log.ApplyProgress(logDto.CompletedValue, item.DailyGoal, logDto.Status);
                return log;
            }).ToList()
        }).ToList();

        dbContext.Habits.AddRange(habits);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Seeded {HabitCount} habits ({ActiveCount} active, {InactiveCount} soft-deleted) with {LogCount} logs from {FileName}.",
            habits.Count,
            habits.Count(h => h.IsActive),
            habits.Count(h => !h.IsActive),
            habits.Sum(h => h.Logs.Count),
            Path.GetFileName(filePath));
    }
}
