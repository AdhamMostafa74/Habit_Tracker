using Habit_Tracker.Domain.Enums;

namespace Habit_Tracker.Domain.Entities;

public class HabitLog
{
    public int Id { get; set; }
    public int HabitId { get; set; }
    public HabitLogStatus Status { get; set; } = HabitLogStatus.Pending;
    public DateOnly Date { get; set; }

    public Habit Habit { get; set; } = null!;
}

