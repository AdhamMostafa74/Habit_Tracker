using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Habit_Tracker.Api.Common;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = MapException(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception occurred. TraceId: {TraceId}",
                Activity.Current?.Id ?? httpContext.TraceIdentifier);
        }
        else
        {
            logger.LogWarning(exception, "Handled request exception ({StatusCode}): {Message}",
                statusCode, exception.Message);
        }

        httpContext.Response.StatusCode = statusCode;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        problemDetails.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails
        });
    }

    private (int StatusCode, string Title, string Detail) MapException(Exception exception)
    {
        if (exception is BadHttpRequestException badRequest)
        {
            var detail = environment.IsDevelopment()
                ? badRequest.InnerException?.Message ?? badRequest.Message
                : "The request body or parameters could not be parsed. Please check your JSON, enum values, and date formats.";

            return (StatusCodes.Status400BadRequest, "Invalid request", detail);
        }

        if (exception is DbUpdateException { InnerException: SqlException sqlException })
        {
            return sqlException.Number switch
            {
                2601 or 2627 => (
                    StatusCodes.Status409Conflict,
                    "Conflict",
                    "A record with the same unique key already exists."
                ),
                547 => (
                    StatusCodes.Status400BadRequest,
                    "Invalid reference",
                    "The operation violates a foreign key constraint. Ensure referenced records exist."
                ),
                _ => (
                    StatusCodes.Status500InternalServerError,
                    "Database error",
                    environment.IsDevelopment()
                        ? sqlException.Message
                        : "A database error occurred while processing your request."
                )
            };
        }

        return (
            StatusCodes.Status500InternalServerError,
            "Internal server error",
            environment.IsDevelopment()
                ? exception.Message
                : "An unexpected error occurred while processing your request."
        );
    }
}

