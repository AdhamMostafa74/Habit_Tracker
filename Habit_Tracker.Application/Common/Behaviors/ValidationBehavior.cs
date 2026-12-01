using System.Collections.Concurrent;
using System.Reflection;
using FluentValidation;
using Habit_Tracker.Application.Common.Mediator;

namespace Habit_Tracker.Application.Common.Behaviors;

/// <summary>
/// Mediator pipeline behavior that automatically runs all FluentValidation validators
/// for a Command or Query before the handler executes.
/// Short-circuits cleanly with a failed Result/Result&lt;T&gt; (no exception throwing for Result responses).
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private static readonly ConcurrentDictionary<Type, Func<Error, object>> FailureFactories = new();

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var validatorList = validators as IList<IValidator<TRequest>> ?? validators.ToList();
        if (validatorList.Count == 0)
        {
            return await next(cancellationToken);
        }

        var context = new ValidationContext<TRequest>(request);

        var validationResults = await Task.WhenAll(
            validatorList.Select(v => v.ValidateAsync(context, cancellationToken)));

        var failures = validationResults
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count == 0)
        {
            return await next(cancellationToken);
        }

        var errorDictionary = failures
            .GroupBy(f => ToCamelCase(f.PropertyName))
            .ToDictionary(
                g => g.Key,
                g => g.Select(f => f.ErrorMessage).Distinct().ToArray());

        var validationError = Error.Validation(errorDictionary);

        if (TryCreateFailureResponse(validationError, out var response))
        {
            return response;
        }

        throw new ValidationException(failures);
    }

    private static bool TryCreateFailureResponse(Error error, out TResponse response)
    {
        var responseType = typeof(TResponse);

        if (responseType == typeof(Result))
        {
            response = (TResponse)(object)Result.Failure(error);
            return true;
        }

        if (responseType.IsGenericType && responseType.GetGenericTypeDefinition() == typeof(Result<>))
        {
            var factory = FailureFactories.GetOrAdd(responseType, static type =>
            {
                var failureMethod = type.GetMethod(
                    nameof(Result<object>.Failure),
                    BindingFlags.Public | BindingFlags.Static,
                    [typeof(Error)])!;

                return err => failureMethod.Invoke(null, [err])!;
            });

            response = (TResponse)factory(error);
            return true;
        }

        response = default!;
        return false;
    }

    private static string ToCamelCase(string propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
            return string.Empty;

        return char.ToLowerInvariant(propertyName[0]) + propertyName[1..];
    }
}

