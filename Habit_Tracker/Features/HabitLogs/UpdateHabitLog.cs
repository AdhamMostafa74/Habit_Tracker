using System.ComponentModel;
using Habit_Tracker.Database;
using Habit_Tracker.Entities;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Features.HabitLogs;

public static class UpdateHabitLog
{
    public sealed record Request(
        [property: Description("Updated status of the habit log (Pending, Completed, Skipped, Missed).")]
        HabitLogStatus Status,
        [property: Description("Updated calendar date of the log in YYYY-MM-DD format.")]
        DateOnly Date);

    public sealed record Response(
        [property: Description("Unique identifier of the habit log.")]
        int Id,
        [property: Description("ID of the associated habit.")]
        int HabitId,
        [property: Description("Updated completion status of the log.")]
        HabitLogStatus Status,
        [property: Description("Updated calendar date of the log (YYYY-MM-DD).")]
        DateOnly Date);

    public static async Task<IResult> Handle(
        [Description("Unique identifier of the habit log to update.")]
        int id,
        Request request,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (!Enum.IsDefined(request.Status))
            errors["status"] = ["Status must be a valid HabitLogStatus value."];

        if (request.Date == default)
            errors["date"] = ["A valid Date is required."];

        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var log = await dbContext.HabitLogs
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

        if (log is null)
        {
            return Results.Problem(
                title: "Habit log not found",
                detail: $"Habit log with ID {id} was not found.",
                statusCode: StatusCodes.Status404NotFound);
        }

        if (log.Date != request.Date)
        {
            var duplicateExists = await dbContext.HabitLogs
                .AsNoTracking()
                .AnyAsync(
                    l => l.HabitId == log.HabitId && l.Date == request.Date && l.Id != id,
                    cancellationToken);

            if (duplicateExists)
            {
                return Results.Problem(
                    title: "Duplicate habit log",
                    detail: $"A log for habit {log.HabitId} on {request.Date:yyyy-MM-dd} already exists.",
                    statusCode: StatusCodes.Status409Conflict);
            }
        }

        log.Status = request.Status;
        log.Date = request.Date;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Ok(new Response(log.Id, log.HabitId, log.Status, log.Date));
    }
}

