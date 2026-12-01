using FluentValidation;
using Habit_Tracker.Application.Abstractions;
using Habit_Tracker.Application.Common;
using Habit_Tracker.Application.Common.Mediator;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Application.Features.HabitLogs.Commands;

public static class DeleteHabitLog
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
            var log = await dbContext.HabitLogs
                .FirstOrDefaultAsync(l => l.Id == command.Id, cancellationToken);

            if (log is null)
            {
                return Error.NotFound(
                    "Habit log not found",
                    $"Habit log with ID {command.Id} was not found.");
            }

            dbContext.HabitLogs.Remove(log);
            await dbContext.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
    }
}
