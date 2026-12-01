using Habit_Tracker.Domain.Enums;

namespace Habit_Tracker.Infrastructure.Persistence.Seeding;

internal sealed record HabitSeedDto(
    string Name,
    int DailyGoal,
    string? Unit,
    bool IsActive,
    List<HabitLogSeedDto> Logs);

internal sealed record HabitLogSeedDto(
    DateOnly? Date,
    int? DaysAgo,
    int CompletedValue,
    HabitLogStatus? Status);
