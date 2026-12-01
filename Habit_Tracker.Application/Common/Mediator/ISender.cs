namespace Habit_Tracker.Application.Common.Mediator;

/// <summary>
/// Sends a command or query through the mediator pipeline to its single matching handler.
/// Mirrors MediatR's ISender.
/// </summary>
public interface ISender
{
    Task<TResponse> Send<TResponse>(
        IRequest<TResponse> request,
        CancellationToken cancellationToken = default);
}

