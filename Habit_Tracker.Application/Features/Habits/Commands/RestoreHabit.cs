using System.ComponentModel;
using FluentValidation;
using Habit_Tracker.Application.Abstractions;
using Habit_Tracker.Application.Common;
using Habit_Tracker.Application.Common.Mediator;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Application.Features.Habits.Commands;

public static class RestoreHabit
{
    public sealed record Command(int Id) : ICommand<Result<Response>>;

    public sealed record Response(
        [property: Description("Unique identifier of the restored habit.")]
        int Id,
        [property: Description("Display name of the habit.")]
        string Name,
        [property: Description("Target daily goal count.")]
        int DailyGoal,
        [property: Description("Optional unit of measurement.")]
        string? Unit,
        [property: Description("Whether the habit is currently active.")]
        bool IsActive);

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Id must be greater than 0.");
        }
    }

    public sealed class Handler(IAppDbContext dbContext)
        : IRequestHandler<Command, Result<Response>>
    {
        public async Task<Result<Response>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var habit = await dbContext.Habits
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(h => h.Id == command.Id, cancellationToken);

            if (habit is null)
            {
                return Error.NotFound(
                    "Habit not found",
                    $"Habit with ID {command.Id} was not found.");
            }

            if (habit.IsActive)
            {
                return Error.Conflict(
                    "Habit already active",
                    $"Habit with ID {command.Id} is already active.");
            }

            habit.IsActive = true;
            await dbContext.SaveChangesAsync(cancellationToken);

            return new Response(habit.Id, habit.Name, habit.DailyGoal, habit.Unit, habit.IsActive);
        }
    }
}
