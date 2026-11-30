using System.ComponentModel;
using Habit_Tracker.Database;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Features.Habits;

public static class DeleteHabit
{
    public static async Task<IResult> Handle(
        [Description("Unique identifier of the habit to delete.")]
        int id,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var habit = await dbContext.Habits
            .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

        if (habit is null)
        {
            return Results.Problem(
                title: "Habit not found",
                detail: $"Habit with ID {id} was not found.",
                statusCode: StatusCodes.Status404NotFound);
        }

        habit.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }
}

