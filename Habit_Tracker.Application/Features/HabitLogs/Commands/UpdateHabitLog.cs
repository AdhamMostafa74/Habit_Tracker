using System.ComponentModel;
using FluentValidation;
using Habit_Tracker.Application.Abstractions;
using Habit_Tracker.Application.Common;
using Habit_Tracker.Application.Common.Mediator;
using Habit_Tracker.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Application.Features.HabitLogs.Commands;

public static class UpdateHabitLog
{
    public sealed record Command(
        int Id,
        HabitLogStatus Status,
        DateOnly Date) : ICommand<Result<Response>>;

    public sealed record Response(
        [property: Description("Unique identifier of the habit log.")]
        int Id,
        [property: Description("ID of the associated habit.")]
        int HabitId,
        [property: Description("Updated completion status of the log.")]
        HabitLogStatus Status,
        [property: Description("Updated calendar date of the log (YYYY-MM-DD).")]
        DateOnly Date);

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Id must be greater than 0.");

            RuleFor(x => x.Status)
                .IsInEnum().WithMessage("Status must be a valid HabitLogStatus value.");

            RuleFor(x => x.Date)
                .NotEmpty().WithMessage("A valid Date is required.");
        }
    }

    public sealed class Handler(IAppDbContext dbContext)
        : IRequestHandler<Command, Result<Response>>
    {
        public async Task<Result<Response>> Handle(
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

            if (log.Date != command.Date)
            {
                var duplicateExists = await dbContext.HabitLogs
                    .AsNoTracking()
                    .AnyAsync(
                        l => l.HabitId == log.HabitId && l.Date == command.Date && l.Id != command.Id,
                        cancellationToken);

                if (duplicateExists)
                {
                    return Error.Conflict(
                        "Duplicate habit log",
                        $"A log for habit {log.HabitId} on {command.Date:yyyy-MM-dd} already exists.");
                }
            }

            log.Status = command.Status;
            log.Date = command.Date;

            await dbContext.SaveChangesAsync(cancellationToken);

            return new Response(log.Id, log.HabitId, log.Status, log.Date);
        }
    }
}
