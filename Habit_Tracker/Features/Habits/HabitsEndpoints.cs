namespace Habit_Tracker.Features.Habits;

public static class HabitsEndpoints
{
    public static IEndpointRouteBuilder MapHabitsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/habits")
            .WithTags("Habits");

        group.MapPost("/", CreateHabit.Handle)
            .WithName("CreateHabit")
            .WithSummary("Create a new habit")
            .WithDescription("Creates a new habit with a name and daily goal.")
            .Produces<CreateHabit.Response>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/", GetHabits.Handle)
            .WithName("GetHabits")
            .WithSummary("Get all active habits")
            .WithDescription("Returns all active habits ordered by ID.")
            .Produces<List<GetHabits.Response>>(StatusCodes.Status200OK);

        group.MapGet("/all", GetAllHabits.Handle)
            .WithName("GetAllHabits")
            .WithSummary("Get all habits (active and inactive)")
            .WithDescription("Returns all habits including soft-deleted (inactive) habits, ordered by ID.")
            .Produces<List<GetAllHabits.Response>>(StatusCodes.Status200OK);

        group.MapGet("/{id:int}", GetHabitById.Handle)
            .WithName("GetHabitById")
            .WithSummary("Get a habit by ID")
            .WithDescription("Returns a single active habit along with its recorded habit logs.")
            .Produces<GetHabitById.Response>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id:int}", UpdateHabit.Handle)
            .WithName("UpdateHabit")
            .WithSummary("Update an existing active habit")
            .WithDescription("Updates the name and daily goal of an active habit. Disabled habits cannot be edited until restored.")
            .Produces<UpdateHabit.Response>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:int}", DeleteHabit.Handle)
            .WithName("DeleteHabit")
            .WithSummary("Soft-delete a habit")
            .WithDescription("Soft-deletes a habit by setting IsActive to false while preserving its habit logs.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id:int}/restore", RestoreHabit.Handle)
            .WithName("RestoreHabit")
            .WithSummary("Restore a soft-deleted habit")
            .WithDescription("Restores a previously soft-deleted habit by setting IsActive back to true.")
            .Produces<RestoreHabit.Response>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}

