using FluentValidation;
using Habit_Tracker.Application.Abstractions;
using Habit_Tracker.Application.Common;
using Habit_Tracker.Application.Common.Mediator;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Application.Features.Habits.Commands;

public static class DeleteHabit
{
    public sealed record Command(int Id) : ICommand<Result>;

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Id must be greater than 0.");
        }
    }

    public sealed class Handler(IAppDbContext dbContext)
        : IRequestHandler<Command, Result>
    {
        public async Task<Result> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var habit = await dbContext.Habits
                .FirstOrDefaultAsync(h => h.Id == command.Id, cancellationToken);

            if (habit is null)
            {
                return Error.NotFound(
                    "Habit not found",
                    $"Habit with ID {command.Id} was not found.");
            }

            habit.IsActive = false;
            await dbContext.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
    }
}
