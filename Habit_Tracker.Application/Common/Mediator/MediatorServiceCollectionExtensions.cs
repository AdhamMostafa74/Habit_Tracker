using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Habit_Tracker.Application.Common.Mediator;

public static class MediatorServiceCollectionExtensions
{
    /// <summary>
    /// Registers ISender/Mediator and scans the provided assemblies for all IRequestHandler&lt;,&gt; implementations.
    /// </summary>
    public static IServiceCollection AddMediator(
        this IServiceCollection services,
        params Assembly[] assemblies)
    {
        services.AddScoped<ISender, Mediator>();

        var handlerInterfaceType = typeof(IRequestHandler<,>);

        foreach (var assembly in assemblies.Distinct())
        {
            var handlerRegistrations = assembly
                .GetTypes()
                .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
                .SelectMany(t => t.GetInterfaces()
                    .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == handlerInterfaceType)
                    .Select(i => (Service: i, Implementation: t)));

            foreach (var (service, implementation) in handlerRegistrations)
            {
                services.AddScoped(service, implementation);
            }
        }

        return services;
    }
}

