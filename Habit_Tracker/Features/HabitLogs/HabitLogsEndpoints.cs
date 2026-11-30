namespace Habit_Tracker.Features.HabitLogs;

public static class HabitLogsEndpoints
{
    public static IEndpointRouteBuilder MapHabitLogsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/habit-logs")
            .WithTags("HabitLogs");

        group.MapPost("/", CreateHabitLog.Handle)
            .WithName("CreateHabitLog")
            .WithSummary("Create a habit log")
            .WithDescription("Records a daily status log for a habit. Only one log per habit per date is allowed.")
            .Produces<CreateHabitLog.Response>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/", GetHabitLogs.Handle)
            .WithName("GetHabitLogs")
            .WithSummary("Get habit logs")
            .WithDescription("Returns habit logs with optional filters for habit ID, date range, and status.")
            .Produces<List<GetHabitLogs.Response>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{id:int}", GetHabitLogById.Handle)
            .WithName("GetHabitLogById")
            .WithSummary("Get a habit log by ID")
            .WithDescription("Returns a single habit log by its unique identifier.")
            .Produces<GetHabitLogById.Response>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id:int}", UpdateHabitLog.Handle)
            .WithName("UpdateHabitLog")
            .WithSummary("Update a habit log")
            .WithDescription("Updates the status and/or date of an existing habit log.")
            .Produces<UpdateHabitLog.Response>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:int}", DeleteHabitLog.Handle)
            .WithName("DeleteHabitLog")
            .WithSummary("Delete a habit log")
            .WithDescription("Deletes an existing habit log by its unique identifier.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}

