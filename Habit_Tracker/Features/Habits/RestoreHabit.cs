using System.ComponentModel;
using Habit_Tracker.Database;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Features.Habits;

public static class RestoreHabit
{
    public sealed record Response(
        [property: Description("Unique identifier of the restored habit.")]
        int Id,
        [property: Description("Display name of the habit.")]
        string Name,
        [property: Description("Target daily goal count.")]
        int DailyGoal,
        [property: Description("Whether the habit is currently active.")]
        bool IsActive);

    public static async Task<IResult> Handle(
        [Description("Unique identifier of the soft-deleted habit to restore.")]
        int id,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var habit = await dbContext.Habits
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

        if (habit is null)
        {
            return Results.Problem(
                title: "Habit not found",
                detail: $"Habit with ID {id} was not found.",
                statusCode: StatusCodes.Status404NotFound);
        }

        if (habit.IsActive)
        {
            return Results.Problem(
                title: "Habit already active",
                detail: $"Habit with ID {id} is already active.",
                statusCode: StatusCodes.Status409Conflict);
        }

        habit.IsActive = true;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Ok(new Response(habit.Id, habit.Name, habit.DailyGoal, habit.IsActive));
    }
}

