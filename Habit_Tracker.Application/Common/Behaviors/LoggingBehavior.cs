using System.Diagnostics;
using Habit_Tracker.Application.Common.Mediator;
using Microsoft.Extensions.Logging;

namespace Habit_Tracker.Application.Common.Behaviors;

/// <summary>
/// Pipeline behavior that logs request execution time and Result outcome for every command and query.
/// </summary>
public sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).FullName ?? typeof(TRequest).Name;
        var stopwatch = Stopwatch.StartNew();

        logger.LogInformation("Handling {RequestName}", requestName);

        var response = await next(cancellationToken);

        stopwatch.Stop();

        if (response is Result { IsFailure: true } failedResult)
        {
            logger.LogWarning(
                "Handled {RequestName} with failure ({ErrorType}: {ErrorTitle}) in {ElapsedMs}ms",
                requestName,
                failedResult.Error?.Type,
                failedResult.Error?.Title,
                stopwatch.ElapsedMilliseconds);
        }
        else
        {
            logger.LogInformation(
                "Handled {RequestName} successfully in {ElapsedMs}ms",
                requestName,
                stopwatch.ElapsedMilliseconds);
        }

        return response;
    }
}

