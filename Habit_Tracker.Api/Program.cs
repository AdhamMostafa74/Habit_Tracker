using System.Diagnostics;
using System.Text.Json.Serialization;
using Habit_Tracker.Api.Common;
using Habit_Tracker.Api.Endpoints;
using Habit_Tracker.Application;
using Habit_Tracker.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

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
            "A .NET 9 Minimal API following Clean Architecture + Vertical Slice Architecture (CQRS-ready) with EF Core.";
        return Task.CompletedTask;
    });
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    await app.Services.SeedDatabaseAsync();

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

