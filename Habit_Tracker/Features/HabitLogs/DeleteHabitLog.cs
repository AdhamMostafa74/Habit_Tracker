using System.ComponentModel;
using Habit_Tracker.Database;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Features.HabitLogs;

public static class DeleteHabitLog
{
    public static async Task<IResult> Handle(
        [Description("Unique identifier of the habit log to delete.")]
        int id,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var log = await dbContext.HabitLogs
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

        if (log is null)
        {
            return Results.Problem(
                title: "Habit log not found",
                detail: $"Habit log with ID {id} was not found.",
                statusCode: StatusCodes.Status404NotFound);
        }

        dbContext.HabitLogs.Remove(log);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }
}

