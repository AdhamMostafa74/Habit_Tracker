using System.ComponentModel;
using Habit_Tracker.Database;
using Habit_Tracker.Entities;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Features.HabitLogs;

public static class CreateHabitLog
{
    public sealed record Request(
        [property: Description("ID of the habit this log belongs to.")]
        int HabitId,
        [property: Description("Status of the habit for the given date (Pending, Completed, Skipped, Missed).")]
        HabitLogStatus Status,
        [property: Description("Calendar date for this log in YYYY-MM-DD format.")]
        DateOnly Date);

    public sealed record Response(
        [property: Description("Unique identifier of the created habit log.")]
        int Id,
        [property: Description("ID of the associated habit.")]
        int HabitId,
        [property: Description("Completion status of the log.")]
        HabitLogStatus Status,
        [property: Description("Calendar date of the log (YYYY-MM-DD).")]
        DateOnly Date);

    public static async Task<IResult> Handle(
        Request request,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.HabitId <= 0)
            errors["habitId"] = ["HabitId must be greater than 0."];

        if (!Enum.IsDefined(request.Status))
            errors["status"] = ["Status must be a valid HabitLogStatus value."];

        if (request.Date == default)
            errors["date"] = ["A valid Date is required."];

        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var habitExists = await dbContext.Habits
            .AsNoTracking()
            .AnyAsync(h => h.Id == request.HabitId, cancellationToken);

        if (!habitExists)
        {
            return Results.Problem(
                title: "Habit not found",
                detail: $"Habit with ID {request.HabitId} was not found.",
                statusCode: StatusCodes.Status404NotFound);
        }

        var duplicateExists = await dbContext.HabitLogs
            .AsNoTracking()
            .AnyAsync(l => l.HabitId == request.HabitId && l.Date == request.Date, cancellationToken);

        if (duplicateExists)
        {
            return Results.Problem(
                title: "Duplicate habit log",
                detail: $"A log for habit {request.HabitId} on {request.Date:yyyy-MM-dd} already exists.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var log = new HabitLog
        {
            HabitId = request.HabitId,
            Status = request.Status,
            Date = request.Date
        };

        dbContext.HabitLogs.Add(log);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new Response(log.Id, log.HabitId, log.Status, log.Date);
        return Results.CreatedAtRoute("GetHabitLogById", new { id = log.Id }, response);
    }
}

