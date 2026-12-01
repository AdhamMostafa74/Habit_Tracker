namespace Habit_Tracker.Application.Common.Mediator;

/// <summary>
/// Represents the next step in the mediator request pipeline (another behavior or the final handler).
/// Mirrors MediatR's RequestHandlerDelegate&lt;TResponse&gt;.
/// </summary>
public delegate Task<TResponse> RequestHandlerDelegate<TResponse>(CancellationToken cancellationToken = default);

/// <summary>
/// Pipeline behavior that wraps request handler execution for cross-cutting concerns
/// (logging, validation, metrics, transactions, caching, etc.).
/// Mirrors MediatR's IPipelineBehavior&lt;TRequest, TResponse&gt;.
/// </summary>
public interface IPipelineBehavior<in TRequest, TResponse>
    where TRequest : notnull
{
    Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken);
}

