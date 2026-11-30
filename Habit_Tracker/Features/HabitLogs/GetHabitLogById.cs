using System.ComponentModel;
using Habit_Tracker.Database;
using Habit_Tracker.Entities;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Features.HabitLogs;

public static class GetHabitLogById
{
    public sealed record Response(
        [property: Description("Unique identifier of the habit log.")]
        int Id,
        [property: Description("ID of the associated habit.")]
        int HabitId,
        [property: Description("Display name of the associated habit.")]
        string HabitName,
        [property: Description("Completion status of the log.")]
        HabitLogStatus Status,
        [property: Description("Calendar date of the log (YYYY-MM-DD).")]
        DateOnly Date);

    public static async Task<IResult> Handle(
        [Description("Unique identifier of the habit log to retrieve.")]
        int id,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var log = await dbContext.HabitLogs
            .AsNoTracking()
            .Where(l => l.Id == id)
            .Select(l => new Response(l.Id, l.HabitId, l.Habit.Name, l.Status, l.Date))
            .FirstOrDefaultAsync(cancellationToken);

        if (log is null)
        {
            return Results.Problem(
                title: "Habit log not found",
                detail: $"Habit log with ID {id} was not found.",
                statusCode: StatusCodes.Status404NotFound);
        }

        return Results.Ok(log);
    }
}

