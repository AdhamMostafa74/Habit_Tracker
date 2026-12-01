using Habit_Tracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Habit_Tracker.Infrastructure.Persistence.Configurations;

public class HabitLogConfiguration : IEntityTypeConfiguration<HabitLog>
{
    public void Configure(EntityTypeBuilder<HabitLog> builder)
    {
        builder.ToTable("HabitLogs");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.HabitId)
            .IsRequired();

        builder.Property(l => l.CompletedValue)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(l => l.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(l => l.Date)
            .IsRequired();

        builder.HasIndex(l => new { l.HabitId, l.Date })
            .IsUnique();

        builder.HasQueryFilter(l => l.Habit.IsActive);
    }
}

