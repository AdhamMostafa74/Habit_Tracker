using System.ComponentModel;
using FluentValidation;
using Habit_Tracker.Application.Abstractions;
using Habit_Tracker.Application.Common;
using Habit_Tracker.Application.Common.Mediator;
using Habit_Tracker.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Application.Features.HabitLogs.Queries;

public static class GetHabitLogs
{
    public sealed record Query(
        int? HabitId,
        DateOnly? From,
        DateOnly? To,
        HabitLogStatus? Status) : IQuery<Result<List<Response>>>;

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
            RuleFor(x => x.HabitId)
                .GreaterThan(0)
                .When(x => x.HabitId.HasValue)
                .WithMessage("HabitId must be greater than 0.");

            RuleFor(x => x.Status)
                .IsInEnum()
                .When(x => x.Status.HasValue)
                .WithMessage("Status must be a valid HabitLogStatus value.");

            RuleFor(x => x.From)
                .LessThanOrEqualTo(x => x.To!.Value)
                .When(x => x.From.HasValue && x.To.HasValue)
                .WithMessage("'from' date must be earlier than or equal to 'to' date.");
        }
    }

    public sealed class Handler(IAppDbContext dbContext)
        : IRequestHandler<Query, Result<List<Response>>>
    {
        public async Task<Result<List<Response>>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var logsQuery = dbContext.HabitLogs.AsNoTracking();

            if (query.HabitId.HasValue)
                logsQuery = logsQuery.Where(l => l.HabitId == query.HabitId.Value);

            if (query.From.HasValue)
                logsQuery = logsQuery.Where(l => l.Date >= query.From.Value);

            if (query.To.HasValue)
                logsQuery = logsQuery.Where(l => l.Date <= query.To.Value);

            if (query.Status.HasValue)
                logsQuery = logsQuery.Where(l => l.Status == query.Status.Value);

            var logs = await logsQuery
                .OrderByDescending(l => l.Date)
                .ThenByDescending(l => l.Id)
                .Select(l => new Response(
                    l.Id,
                    l.HabitId,
                    l.Habit.Name,
                    l.CompletedValue,
                    l.Habit.DailyGoal,
                    l.Habit.Unit,
                    l.Status,
                    l.Date))
                .ToListAsync(cancellationToken);

            return logs;
        }
    }
}
