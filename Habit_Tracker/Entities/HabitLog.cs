namespace Habit_Tracker.Entities;

public enum HabitLogStatus
{
    Pending,
    Completed,
    Skipped,
    Missed
}

public class HabitLog
{
    public int Id { get; set; }
    public int HabitId { get; set; }
    public HabitLogStatus Status { get; set; } = HabitLogStatus.Pending;
    public DateOnly Date { get; set; }

    public Habit Habit { get; set; } = null!;
}

