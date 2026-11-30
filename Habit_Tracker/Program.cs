using System.Diagnostics;
using System.Text.Json.Serialization;
using Habit_Tracker.Common;
using Habit_Tracker.Database;
using Habit_Tracker.Features.HabitLogs;
using Habit_Tracker.Features.Habits;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] =
            Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
    };
});

builder.Services.AddOpenApi("v1", options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Habit Tracker API";
        document.Info.Version = "v1";
        document.Info.Description =
            "A .NET 9 Minimal API using Vertical Slice Architecture and EF Core for tracking daily habits and habit logs.";
        return Task.CompletedTask;
    });
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Habit Tracker API v1");
        options.DocumentTitle = "Habit Tracker API — Swagger UI";
    });
}

app.UseHttpsRedirection();

app.MapHabitsEndpoints();
app.MapHabitLogsEndpoints();

app.Run();
