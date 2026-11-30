using System.ComponentModel;
using Habit_Tracker.Database;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Features.Habits;

public static class UpdateHabit
{
    public sealed record Request(
        [property: Description("Updated display name of the habit (max 200 characters).")]
        string Name,
        [property: Description("Updated target daily goal count (must be greater than 0).")]
        int DailyGoal);

    public sealed record Response(
        [property: Description("Unique identifier of the habit.")]
        int Id,
        [property: Description("Updated display name of the habit.")]
        string Name,
        [property: Description("Updated target daily goal count.")]
        int DailyGoal);

    public static async Task<IResult> Handle(
        [Description("Unique identifier of the habit to update.")]
        int id,
        Request request,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Name))
            errors["name"] = ["Name is required."];
        else if (request.Name.Trim().Length > 200)
            errors["name"] = ["Name must not exceed 200 characters."];

        if (request.DailyGoal <= 0)
            errors["dailyGoal"] = ["DailyGoal must be greater than 0."];

        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var habit = await dbContext.Habits
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

        if (habit is null)
        {
            return Results.Problem(
                title: "Habit not found",
                detail: $"Habit with ID {id} was not found.",
                statusCode: StatusCodes.Status404NotFound);
        }

        if (!habit.IsActive)
        {
            return Results.Problem(
                title: "Habit is inactive",
                detail: $"Habit with ID {id} is disabled and cannot be edited. Restore it first.",
                statusCode: StatusCodes.Status409Conflict);
        }

        habit.Name = request.Name.Trim();
        habit.DailyGoal = request.DailyGoal;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Ok(new Response(habit.Id, habit.Name, habit.DailyGoal));
    }
}

