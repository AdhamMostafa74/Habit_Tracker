using System.ComponentModel;
using Habit_Tracker.Database;
using Habit_Tracker.Entities;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Features.HabitLogs;

public static class GetHabitLogs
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
        [Description("Optional habit ID to filter logs by.")]
        int? habitId,
        [Description("Optional inclusive start date filter (YYYY-MM-DD).")]
        DateOnly? from,
        [Description("Optional inclusive end date filter (YYYY-MM-DD).")]
        DateOnly? to,
        [Description("Optional status filter (Pending, Completed, Skipped, Missed).")]
        HabitLogStatus? status,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["from"] = ["'from' date must be earlier than or equal to 'to' date."]
            });
        }

        var query = dbContext.HabitLogs.AsNoTracking();

        if (habitId.HasValue)
            query = query.Where(l => l.HabitId == habitId.Value);

        if (from.HasValue)
            query = query.Where(l => l.Date >= from.Value);

        if (to.HasValue)
            query = query.Where(l => l.Date <= to.Value);

        if (status.HasValue)
            query = query.Where(l => l.Status == status.Value);

        var logs = await query
            .OrderByDescending(l => l.Date)
            .ThenByDescending(l => l.Id)
            .Select(l => new Response(l.Id, l.HabitId, l.Habit.Name, l.Status, l.Date))
            .ToListAsync(cancellationToken);

        return Results.Ok(logs);
    }
}

