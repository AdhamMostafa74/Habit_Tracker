using Habit_Tracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Habit> Habits { get; }
    DbSet<HabitLog> HabitLogs { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

