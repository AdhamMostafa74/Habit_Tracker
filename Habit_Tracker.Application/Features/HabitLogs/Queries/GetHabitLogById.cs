using System.ComponentModel;
using FluentValidation;
using Habit_Tracker.Application.Abstractions;
using Habit_Tracker.Application.Common;
using Habit_Tracker.Application.Common.Mediator;
using Habit_Tracker.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Application.Features.HabitLogs.Queries;

public static class GetHabitLogById
{
    public sealed record Query(int Id) : IQuery<Result<Response>>;

    public sealed record Response(
        [property: Description("Unique identifier of the habit log.")]
        int Id,
        [property: Description("ID of the associated habit.")]
        int HabitId,
        [property: Description("Display name of the associated habit.")]
        string HabitName,
        [property: Description("Numeric progress completed toward the daily goal.")]
        int CompletedValue,
        [property: Description("Target daily goal count of the associated habit.")]
        int DailyGoal,
        [property: Description("Optional unit of measurement of the associated habit.")]
        string? Unit,
        [property: Description("Completion status of the log.")]
        HabitLogStatus Status,
        [property: Description("Calendar date of the log (YYYY-MM-DD).")]
        DateOnly Date);

    public sealed class Validator : AbstractValidator<Query>
    {
        public Validator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Id must be greater than 0.");
        }
    }

    public sealed class Handler(IAppDbContext dbContext)
        : IRequestHandler<Query, Result<Response>>
    {
        public async Task<Result<Response>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var log = await dbContext.HabitLogs
                .AsNoTracking()
                .Where(l => l.Id == query.Id)
                .Select(l => new Response(
                    l.Id,
                    l.HabitId,
                    l.Habit.Name,
                    l.CompletedValue,
                    l.Habit.DailyGoal,
                    l.Habit.Unit,
                    l.Status,
                    l.Date))
                .FirstOrDefaultAsync(cancellationToken);

            if (log is null)
            {
                return Error.NotFound(
                    "Habit log not found",
                    $"Habit log with ID {query.Id} was not found.");
            }

            return log;
        }
    }
}
