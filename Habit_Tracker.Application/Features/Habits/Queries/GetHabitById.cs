using System.ComponentModel;
using FluentValidation;
using Habit_Tracker.Application.Abstractions;
using Habit_Tracker.Application.Common;
using Habit_Tracker.Application.Common.Mediator;
using Habit_Tracker.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Application.Features.Habits.Queries;

public static class GetHabitById
{
    public sealed record Query(int Id) : IQuery<Result<Response>>;

    public sealed record LogSummary(
        [property: Description("Unique identifier of the habit log.")]
        int Id,
        [property: Description("Calendar date of the log (YYYY-MM-DD).")]
        DateOnly Date,
        [property: Description("Numeric progress completed toward the daily goal.")]
        int CompletedValue,
        [property: Description("Completion status of the log.")]
        HabitLogStatus Status);

    public sealed record Response(
        [property: Description("Unique identifier of the habit.")]
        int Id,
        [property: Description("Display name of the habit.")]
        string Name,
        [property: Description("Target daily goal count.")]
        int DailyGoal,
        [property: Description("Optional unit of measurement.")]
        string? Unit,
        [property: Description("Logs recorded for this habit ordered by date descending.")]
        IReadOnlyList<LogSummary> Logs);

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
            var habit = await dbContext.Habits
                .AsNoTracking()
                .Where(h => h.Id == query.Id)
                .Select(h => new Response(
                    h.Id,
                    h.Name,
                    h.DailyGoal,
                    h.Unit,
                    h.Logs
                        .OrderByDescending(l => l.Date)
                        .Select(l => new LogSummary(l.Id, l.Date, l.CompletedValue, l.Status))
                        .ToList()))
                .FirstOrDefaultAsync(cancellationToken);

            if (habit is null)
            {
                return Error.NotFound(
                    "Habit not found",
                    $"Habit with ID {query.Id} was not found.");
            }

            return habit;
        }
    }
}
