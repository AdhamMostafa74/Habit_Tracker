using System.ComponentModel;
using Habit_Tracker.Database;
using Habit_Tracker.Entities;

namespace Habit_Tracker.Features.Habits;

public static class CreateHabit
{
    public sealed record Request(
        [property: Description("The display name of the habit (max 200 characters).")]
        string Name,
        [property: Description("The target daily goal count (must be greater than 0).")]
        int DailyGoal);

    public sealed record Response(
        [property: Description("Unique identifier of the created habit.")]
        int Id,
        [property: Description("Display name of the habit.")]
        string Name,
        [property: Description("Target daily goal count.")]
        int DailyGoal);

    public static async Task<IResult> Handle(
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

        var habit = new Habit
        {
            Name = request.Name.Trim(),
            DailyGoal = request.DailyGoal
        };

        dbContext.Habits.Add(habit);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new Response(habit.Id, habit.Name, habit.DailyGoal);
        return Results.CreatedAtRoute("GetHabitById", new { id = habit.Id }, response);
    }
}

