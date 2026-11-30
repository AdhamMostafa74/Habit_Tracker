using System.ComponentModel;
using Habit_Tracker.Database;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Features.Habits;

public static class GetHabits
{
    public sealed record Response(
        [property: Description("Unique identifier of the habit.")]
        int Id,
        [property: Description("Display name of the habit.")]
        string Name,
        [property: Description("Target daily goal count.")]
        int DailyGoal);

    public static async Task<IResult> Handle(
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var habits = await dbContext.Habits
            .AsNoTracking()
            .OrderBy(h => h.Id)
            .Select(h => new Response(h.Id, h.Name, h.DailyGoal))
            .ToListAsync(cancellationToken);

        return Results.Ok(habits);
    }
}

