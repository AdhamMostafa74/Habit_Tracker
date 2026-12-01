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
        [property: Description("Numeric progress completed toward the daily goal (0 or greater).")]
        int CompletedValue,
        [property: Description("Calendar date for this log in YYYY-MM-DD format.")]
        DateOnly Date,
        [property: Description("Optional status override (Skipped or Missed). Otherwise auto-derived from CompletedValue vs DailyGoal.")]
        HabitLogStatus? Status = null) : ICommand<Result<Response>>;

    public sealed record Response(
        [property: Description("Unique identifier of the created habit log.")]
        int Id,
        [property: Description("ID of the associated habit.")]
        int HabitId,
        [property: Description("Numeric progress completed toward the daily goal.")]
        int CompletedValue,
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

            RuleFor(x => x.CompletedValue)
                .GreaterThanOrEqualTo(0).WithMessage("CompletedValue must be 0 or greater.");

            RuleFor(x => x.Status)
                .IsInEnum()
                .When(x => x.Status.HasValue)
                .WithMessage("Status must be a valid HabitLogStatus value.");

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
            var habit = await dbContext.Habits
                .AsNoTracking()
                .Where(h => h.Id == command.HabitId)
                .Select(h => new { h.Id, h.DailyGoal })
                .FirstOrDefaultAsync(cancellationToken);

            if (habit is null)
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
                Date = command.Date
            };

            log.ApplyProgress(command.CompletedValue, habit.DailyGoal, command.Status);

            dbContext.HabitLogs.Add(log);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new Response(log.Id, log.HabitId, log.CompletedValue, log.Status, log.Date);
        }
    }
}
