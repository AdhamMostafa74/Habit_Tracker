using System.ComponentModel;
using FluentValidation;
using Habit_Tracker.Application.Abstractions;
using Habit_Tracker.Application.Common;
using Habit_Tracker.Application.Common.Mediator;
using Habit_Tracker.Domain.Entities;
using Habit_Tracker.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Application.Features.HabitLogs.Commands;

public static class CreateHabitLog
{
    public sealed record Command(
        [property: Description("ID of the habit this log belongs to.")]
        int HabitId,
        [property: Description("Status of the habit for the given date (Pending, Completed, Skipped, Missed).")]
        HabitLogStatus Status,
        [property: Description("Calendar date for this log in YYYY-MM-DD format.")]
        DateOnly Date) : ICommand<Result<Response>>;

    public sealed record Response(
        [property: Description("Unique identifier of the created habit log.")]
        int Id,
        [property: Description("ID of the associated habit.")]
        int HabitId,
        [property: Description("Completion status of the log.")]
        HabitLogStatus Status,
        [property: Description("Calendar date of the log (YYYY-MM-DD).")]
        DateOnly Date);

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.HabitId)
                .GreaterThan(0).WithMessage("HabitId must be greater than 0.");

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
            var habitExists = await dbContext.Habits
                .AsNoTracking()
                .AnyAsync(h => h.Id == command.HabitId, cancellationToken);

            if (!habitExists)
            {
                return Error.NotFound(
                    "Habit not found",
                    $"Habit with ID {command.HabitId} was not found.");
            }

            var duplicateExists = await dbContext.HabitLogs
                .AsNoTracking()
                .AnyAsync(l => l.HabitId == command.HabitId && l.Date == command.Date, cancellationToken);

            if (duplicateExists)
            {
                return Error.Conflict(
                    "Duplicate habit log",
                    $"A log for habit {command.HabitId} on {command.Date:yyyy-MM-dd} already exists.");
            }

            var log = new HabitLog
            {
                HabitId = command.HabitId,
                Status = command.Status,
                Date = command.Date
            };

            dbContext.HabitLogs.Add(log);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new Response(log.Id, log.HabitId, log.Status, log.Date);
        }
    }
}
