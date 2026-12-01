using Microsoft.Extensions.DependencyInjection;

namespace Habit_Tracker.Application.Common.Mediator;

/// <summary>
/// Base wrapper abstraction that erases the concrete TRequest type so Mediator can
/// invoke the closed generic handler without dynamic dispatch or MethodInfo.Invoke per request.
/// Mirrors MediatR's internal RequestHandlerWrapper&lt;TResponse&gt;.
/// </summary>
internal abstract class RequestHandlerWrapper<TResponse>
{
    public abstract Task<TResponse> Handle(
        IRequest<TResponse> request,
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken);
}

/// <summary>
/// Strongly-typed wrapper instantiated once per concrete (TRequest, TResponse) pair and cached.
/// Resolves the handler and all registered IPipelineBehavior&lt;TRequest, TResponse&gt; instances
/// from DI, then chains them in reverse registration order around the handler.
/// </summary>
internal sealed class RequestHandlerWrapperImpl<TRequest, TResponse> : RequestHandlerWrapper<TResponse>
    where TRequest : IRequest<TResponse>
{
    public override Task<TResponse> Handle(
        IRequest<TResponse> request,
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken)
    {
        var typedRequest = (TRequest)request;

        var handler = serviceProvider.GetRequiredService<IRequestHandler<TRequest, TResponse>>();

        RequestHandlerDelegate<TResponse> handlerDelegate =
            ct => handler.Handle(typedRequest, ct == default ? cancellationToken : ct);

        var behaviors = serviceProvider.GetServices<IPipelineBehavior<TRequest, TResponse>>();

        var pipeline = behaviors
            .Reverse()
            .Aggregate(
                handlerDelegate,
                (next, behavior) =>
                    ct => behavior.Handle(typedRequest, next, ct == default ? cancellationToken : ct));

        return pipeline(cancellationToken);
    }
}

