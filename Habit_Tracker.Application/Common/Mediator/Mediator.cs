using System.Collections.Concurrent;

namespace Habit_Tracker.Application.Common.Mediator;

/// <summary>
/// Default mediator implementation replicating MediatR's wrapper-cached dispatch flow.
/// </summary>
public sealed class Mediator(IServiceProvider serviceProvider) : ISender
{
    private static readonly ConcurrentDictionary<Type, object> RequestHandlerWrappers = new();

    public Task<TResponse> Send<TResponse>(
        IRequest<TResponse> request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var requestType = request.GetType();

        var wrapper = (RequestHandlerWrapper<TResponse>)RequestHandlerWrappers.GetOrAdd(
            requestType,
            static type =>
            {
                var wrapperType = typeof(RequestHandlerWrapperImpl<,>).MakeGenericType(type, typeof(TResponse));
                return Activator.CreateInstance(wrapperType)
                       ?? throw new InvalidOperationException($"Could not create handler wrapper for {type.FullName}.");
            });

        return wrapper.Handle(request, serviceProvider, cancellationToken);
    }
}

