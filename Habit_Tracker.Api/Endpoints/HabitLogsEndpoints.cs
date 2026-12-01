using System.ComponentModel;
using Habit_Tracker.Api.Common;
using Habit_Tracker.Application.Common.Mediator;
using Habit_Tracker.Application.Features.HabitLogs.Commands;
using Habit_Tracker.Application.Features.HabitLogs.Queries;
using Habit_Tracker.Domain.Enums;

namespace Habit_Tracker.Api.Endpoints;

public static class HabitLogsEndpoints
{
    public sealed record UpdateHabitLogRequest(
        [property: Description("Updated numeric progress completed toward the daily goal (0 or greater).")]
        int CompletedValue,
        [property: Description("Updated calendar date of the log in YYYY-MM-DD format.")]
        DateOnly Date,
        [property: Description("Optional status override (Skipped or Missed). Otherwise auto-derived from CompletedValue vs DailyGoal.")]
        HabitLogStatus? Status = null);

    public static IEndpointRouteBuilder MapHabitLogsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/habit-logs")
            .WithTags("HabitLogs");

        group.MapPost("/", async (
                CreateHabitLog.Command command,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(command, cancellationToken);
                return result.ToCreatedResult("GetHabitLogById", response => new { id = response.Id });
            })
            .WithName("CreateHabitLog")
            .WithSummary("Create a habit log")
            .WithDescription("Records a daily status log for a habit. Only one log per habit per date is allowed.")
            .Produces<CreateHabitLog.Response>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/", async (
                [Description("Optional habit ID to filter logs by.")] int? habitId,
                [Description("Optional inclusive start date filter (YYYY-MM-DD).")] DateOnly? from,
                [Description("Optional inclusive end date filter (YYYY-MM-DD).")] DateOnly? to,
                [Description("Optional status filter (Pending, Completed, Skipped, Missed).")] HabitLogStatus? status,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var query = new GetHabitLogs.Query(habitId, from, to, status);
                var result = await sender.Send(query, cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("GetHabitLogs")
            .WithSummary("Get habit logs")
            .WithDescription("Returns habit logs with optional filters for habit ID, date range, and status.")
            .Produces<List<GetHabitLogs.Response>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{id:int}", async (
                [Description("Unique identifier of the habit log to retrieve.")] int id,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new GetHabitLogById.Query(id), cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("GetHabitLogById")
            .WithSummary("Get a habit log by ID")
            .WithDescription("Returns a single habit log by its unique identifier.")
            .Produces<GetHabitLogById.Response>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id:int}", async (
                [Description("Unique identifier of the habit log to update.")] int id,
                UpdateHabitLogRequest request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new UpdateHabitLog.Command(id, request.CompletedValue, request.Date, request.Status);
                var result = await sender.Send(command, cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("UpdateHabitLog")
            .WithSummary("Update a habit log")
            .WithDescription("Updates the status and/or date of an existing habit log.")
            .Produces<UpdateHabitLog.Response>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:int}", async (
                [Description("Unique identifier of the habit log to delete.")] int id,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new DeleteHabitLog.Command(id), cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("DeleteHabitLog")
            .WithSummary("Delete a habit log")
            .WithDescription("Deletes an existing habit log by its unique identifier.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
