using FluentValidation;
using Habit_Tracker.Application.Common.Behaviors;
using Habit_Tracker.Application.Common.Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Habit_Tracker.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddMediator(assembly);
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        // Pipeline execution order: Logging (outermost) -> Validation -> Handler
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}
