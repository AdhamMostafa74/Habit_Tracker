namespace Habit_Tracker.Application.Common.Mediator;

/// <summary>
/// Defines a handler for a specific request type.
/// Mirrors MediatR's IRequestHandler&lt;TRequest, TResponse&gt;.
/// </summary>
public interface IRequestHandler<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
}

