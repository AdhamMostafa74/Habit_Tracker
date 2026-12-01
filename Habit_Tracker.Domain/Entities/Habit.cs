namespace Habit_Tracker.Domain.Entities;

public class Habit
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DailyGoal { get; set; }
    public string? Unit { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<HabitLog> Logs { get; set; } = [];
}
