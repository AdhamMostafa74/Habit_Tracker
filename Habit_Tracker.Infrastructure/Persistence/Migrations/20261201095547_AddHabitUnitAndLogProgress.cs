using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Habit_Tracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHabitUnitAndLogProgress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Unit",
                table: "Habits",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CompletedValue",
                table: "HabitLogs",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Unit",
                table: "Habits");

            migrationBuilder.DropColumn(
                name: "CompletedValue",
                table: "HabitLogs");
        }
    }
}
