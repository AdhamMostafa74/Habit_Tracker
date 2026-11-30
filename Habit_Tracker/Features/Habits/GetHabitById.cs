using System.ComponentModel;
using Habit_Tracker.Database;
using Habit_Tracker.Entities;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Features.Habits;

public static class GetHabitById
{
    public sealed record LogSummary(
        [property: Description("Unique identifier of the habit log.")]
        int Id,
        [property: Description("Calendar date of the log (YYYY-MM-DD).")]
        DateOnly Date,
        [property: Description("Completion status of the log.")]
        HabitLogStatus Status);

    public sealed record Response(
        [property: Description("Unique identifier of the habit.")]
        int Id,
        [property: Description("Display name of the habit.")]
        string Name,
        [property: Description("Target daily goal count.")]
        int DailyGoal,
        [property: Description("Logs recorded for this habit ordered by date descending.")]
        IReadOnlyList<LogSummary> Logs);

    public static async Task<IResult> Handle(
        [Description("Unique identifier of the habit to retrieve.")]
        int id,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var habit = await dbContext.Habits
            .AsNoTracking()
            .Where(h => h.Id == id)
            .Select(h => new Response(
                h.Id,
                h.Name,
                h.DailyGoal,
                h.Logs
                    .OrderByDescending(l => l.Date)
                    .Select(l => new LogSummary(l.Id, l.Date, l.Status))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        if (habit is null)
        {
            return Results.Problem(
                title: "Habit not found",
                detail: $"Habit with ID {id} was not found.",
                statusCode: StatusCodes.Status404NotFound);
        }

        return Results.Ok(habit);
    }
}

