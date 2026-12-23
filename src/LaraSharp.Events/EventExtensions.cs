using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LaraSharp.Events;

/// <summary>Registers events and listeners.</summary>
public static class EventExtensions
{
    /// <summary>Adds <see cref="IEventDispatcher"/>, scoped so that listeners come from the caller's scope.</summary>
    public static IServiceCollection AddLaraSharpEvents(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddScoped<IEventDispatcher, EventDispatcher>();
        return services;
    }

    /// <summary>
    /// Adds a scoped listener for an event. Listeners run in the order they are added; adding the same listener
    /// for the same event again has no effect.
    /// </summary>
    public static IServiceCollection AddListener<TEvent, TListener>(this IServiceCollection services)
        where TEvent : notnull
        where TListener : class, IEventListener<TEvent>
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddLaraSharpEvents();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IEventListener<TEvent>, TListener>());
        return services;
    }
}
