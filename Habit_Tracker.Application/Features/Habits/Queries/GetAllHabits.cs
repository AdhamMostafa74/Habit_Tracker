using System.ComponentModel;
using Habit_Tracker.Application.Abstractions;
using Habit_Tracker.Application.Common;
using Habit_Tracker.Application.Common.Mediator;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Application.Features.Habits.Queries;

public static class GetAllHabits
{
    public sealed record Query : IQuery<Result<List<Response>>>;

    public sealed record Response(
        [property: Description("Unique identifier of the habit.")]
        int Id,
        [property: Description("Display name of the habit.")]
        string Name,
        [property: Description("Target daily goal count.")]
        int DailyGoal,
        [property: Description("Optional unit of measurement.")]
        string? Unit,
        [property: Description("Whether the habit is currently active (true) or soft-deleted (false).")]
        bool IsActive);

    public sealed class Handler(IAppDbContext dbContext)
        : IRequestHandler<Query, Result<List<Response>>>
    {
        public async Task<Result<List<Response>>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var habits = await dbContext.Habits
                .AsNoTracking()
                .IgnoreQueryFilters()
                .OrderBy(h => h.Id)
                .Select(h => new Response(h.Id, h.Name, h.DailyGoal, h.Unit, h.IsActive))
                .ToListAsync(cancellationToken);

            return habits;
        }
    }
}
