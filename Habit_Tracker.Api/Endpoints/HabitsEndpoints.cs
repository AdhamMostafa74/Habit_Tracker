using System.ComponentModel;
using Habit_Tracker.Api.Common;
using Habit_Tracker.Application.Common.Mediator;
using Habit_Tracker.Application.Features.Habits.Commands;
using Habit_Tracker.Application.Features.Habits.Queries;

namespace Habit_Tracker.Api.Endpoints;

public static class HabitsEndpoints
{
    public sealed record UpdateHabitRequest(
        [property: Description("Updated display name of the habit (max 200 characters).")]
        string Name,
        [property: Description("Updated target daily goal count (must be greater than 0).")]
        int DailyGoal,
        [property: Description("Optional unit of measurement (e.g., glasses, minutes, pages; max 50 characters).")]
        string? Unit = null);

    public static IEndpointRouteBuilder MapHabitsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/habits")
            .WithTags("Habits");

        group.MapPost("/", async (
                CreateHabit.Command command,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(command, cancellationToken);
                return result.ToCreatedResult("GetHabitById", response => new { id = response.Id });
            })
            .WithName("CreateHabit")
            .WithSummary("Create a new habit")
            .WithDescription("Creates a new habit with a name and daily goal.")
            .Produces<CreateHabit.Response>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/", async (
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new GetHabits.Query(), cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("GetHabits")
            .WithSummary("Get all active habits")
            .WithDescription("Returns all active habits ordered by ID.")
            .Produces<List<GetHabits.Response>>(StatusCodes.Status200OK);

        group.MapGet("/all", async (
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new GetAllHabits.Query(), cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("GetAllHabits")
            .WithSummary("Get all habits (active and inactive)")
            .WithDescription("Returns all habits including soft-deleted (inactive) habits, ordered by ID.")
            .Produces<List<GetAllHabits.Response>>(StatusCodes.Status200OK);

        group.MapGet("/{id:int}", async (
                [Description("Unique identifier of the habit to retrieve.")] int id,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new GetHabitById.Query(id), cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("GetHabitById")
            .WithSummary("Get a habit by ID")
            .WithDescription("Returns a single active habit along with its recorded habit logs.")
            .Produces<GetHabitById.Response>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id:int}", async (
                [Description("Unique identifier of the habit to update.")] int id,
                UpdateHabitRequest request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new UpdateHabit.Command(id, request.Name, request.DailyGoal, request.Unit);
                var result = await sender.Send(command, cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("UpdateHabit")
            .WithSummary("Update an existing active habit")
            .WithDescription("Updates the name and daily goal of an active habit. Disabled habits cannot be edited until restored.")
            .Produces<UpdateHabit.Response>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:int}", async (
                [Description("Unique identifier of the habit to soft-delete.")] int id,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new DeleteHabit.Command(id), cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("DeleteHabit")
            .WithSummary("Soft-delete a habit")
            .WithDescription("Soft-deletes a habit by setting IsActive to false while preserving its habit logs.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id:int}/restore", async (
                [Description("Unique identifier of the soft-deleted habit to restore.")] int id,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new RestoreHabit.Command(id), cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("RestoreHabit")
            .WithSummary("Restore a soft-deleted habit")
            .WithDescription("Restores a previously soft-deleted habit by setting IsActive back to true.")
            .Produces<RestoreHabit.Response>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
