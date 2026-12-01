namespace Habit_Tracker.Application.Common.Mediator;

/// <summary>
/// Non-generic marker interface for all mediator requests.
/// </summary>
public interface IBaseRequest;

/// <summary>
/// Marker interface representing a request with a typed response.
/// Mirrors MediatR's IRequest&lt;TResponse&gt;.
/// </summary>
public interface IRequest<out TResponse> : IBaseRequest;

/// <summary>
/// CQRS marker interface for write/state-mutating commands.
/// </summary>
public interface ICommand<out TResponse> : IRequest<TResponse>;

/// <summary>
/// CQRS marker interface for read-only queries.
/// </summary>
public interface IQuery<out TResponse> : IRequest<TResponse>;

