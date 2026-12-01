using System.ComponentModel;
using FluentValidation;
using Habit_Tracker.Application.Abstractions;
using Habit_Tracker.Application.Common;
using Habit_Tracker.Application.Common.Mediator;
using Habit_Tracker.Domain.Entities;

namespace Habit_Tracker.Application.Features.Habits.Commands;

public static class CreateHabit
{
    public sealed record Command(
        [property: Description("The display name of the habit (max 200 characters).")]
        string Name,
        [property: Description("The target daily goal count (must be greater than 0).")]
        int DailyGoal,
        [property: Description("Optional unit of measurement (e.g., glasses, minutes, pages; max 50 characters).")]
        string? Unit = null) : ICommand<Result<Response>>;

    public sealed record Response(
        [property: Description("Unique identifier of the created habit.")]
        int Id,
        [property: Description("Display name of the habit.")]
        string Name,
        [property: Description("Target daily goal count.")]
        int DailyGoal,
        [property: Description("Optional unit of measurement.")]
        string? Unit);

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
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
            var habit = new Habit
            {
                Name = command.Name.Trim(),
                DailyGoal = command.DailyGoal,
                Unit = string.IsNullOrWhiteSpace(command.Unit) ? null : command.Unit.Trim()
            };

            dbContext.Habits.Add(habit);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new Response(habit.Id, habit.Name, habit.DailyGoal, habit.Unit);
        }
    }
}
