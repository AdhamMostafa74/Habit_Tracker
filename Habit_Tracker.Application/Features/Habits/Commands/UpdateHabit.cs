using System.ComponentModel;
using FluentValidation;
using Habit_Tracker.Application.Abstractions;
using Habit_Tracker.Application.Common;
using Habit_Tracker.Application.Common.Mediator;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Application.Features.Habits.Commands;

public static class UpdateHabit
{
    public sealed record Command(
        int Id,
        string Name,
        int DailyGoal,
        string? Unit = null) : ICommand<Result<Response>>;

    public sealed record Response(
        [property: Description("Unique identifier of the habit.")]
        int Id,
        [property: Description("Updated display name of the habit.")]
        string Name,
        [property: Description("Updated target daily goal count.")]
        int DailyGoal,
        [property: Description("Optional unit of measurement.")]
        string? Unit);

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Id must be greater than 0.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Name is required.")
                .Must(name => name.Trim().Length <= 200)
                .WithMessage("Name must not exceed 200 characters.")
                .When(x => !string.IsNullOrWhiteSpace(x.Name), ApplyConditionTo.CurrentValidator);

            RuleFor(x => x.DailyGoal)
                .GreaterThan(0).WithMessage("DailyGoal must be greater than 0.");

            RuleFor(x => x.Unit)
                .Must(unit => unit!.Trim().Length <= 50)
                .When(x => !string.IsNullOrWhiteSpace(x.Unit))
                .WithMessage("Unit must not exceed 50 characters.");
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

            if (!habit.IsActive)
            {
                return Error.Conflict(
                    "Habit is inactive",
                    $"Habit with ID {command.Id} is disabled and cannot be edited. Restore it first.");
            }

            habit.Name = command.Name.Trim();
            habit.DailyGoal = command.DailyGoal;
            habit.Unit = string.IsNullOrWhiteSpace(command.Unit) ? null : command.Unit.Trim();

            await dbContext.SaveChangesAsync(cancellationToken);

            return new Response(habit.Id, habit.Name, habit.DailyGoal, habit.Unit);
        }
    }
}
