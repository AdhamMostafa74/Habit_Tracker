using Habit_Tracker.Domain.Enums;

namespace Habit_Tracker.Domain.Entities;

public class HabitLog
{
    public int Id { get; set; }
    public int HabitId { get; set; }
    public int CompletedValue { get; set; }
    public HabitLogStatus Status { get; set; } = HabitLogStatus.Pending;
    public DateOnly Date { get; set; }

    public Habit Habit { get; set; } = null!;

    public void ApplyProgress(int completedValue, int dailyGoal, HabitLogStatus? statusOverride = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(completedValue);

        CompletedValue = completedValue;

        if (statusOverride is HabitLogStatus.Skipped or HabitLogStatus.Missed)
        {
            Status = statusOverride.Value;
            return;
        }

        Status = completedValue >= dailyGoal
            ? HabitLogStatus.Completed
            : HabitLogStatus.Pending;
    }
}
