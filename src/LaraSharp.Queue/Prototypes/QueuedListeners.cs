using LaraSharp.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LaraSharp.Queue.Prototypes;

/// <summary>Registers event listeners that run from the queue.</summary>
public static class QueuedListenerExtensions
{
    /// <summary>
    /// Adds a listener that does not run while the event is dispatched. Dispatching saves a job at once, and the
    /// worker runs the listener later, with the queue's retries. The event is saved as JSON, as
    /// <typeparamref name="TEvent"/>. It needs <c>AddLaraSharpQueue&lt;TContext&gt;</c>.
    /// </summary>
    /// <remarks>
    /// The job is not part of a transaction of the caller. When it must be, add a job with
    /// <see cref="IJobQueue.Add{TJob}"/> before <c>SaveChanges</c> instead.
    /// </remarks>
    /// <param name="services">The application's service collection.</param>
    /// <param name="name">The job name saved for this listener; see <c>AddJob</c> for the rules.</param>
    public static IServiceCollection AddQueuedListener<TEvent, TListener>(this IServiceCollection services, string name)
        where TEvent : class
        where TListener : class, IEventListener<TEvent>
    {
        ArgumentNullException.ThrowIfNull(services);
        if (typeof(TEvent).IsAbstract)
        {
            throw new InvalidOperationException(
                $"The event {typeof(TEvent).Name} must be a class that can be created to be queued.");
        }

        services.AddJob<QueuedEvent<TEvent, TListener>, QueuedListenerHandler<TEvent, TListener>>(name);
        services.TryAddScoped<TListener>();
        services.AddListener<TEvent, EnqueueListener<TEvent, TListener>>();
        return services;
    }
}

/// <summary>The job of one queued listener. The listener's type makes the job type unique.</summary>
internal sealed record QueuedEvent<TEvent, TListener>(TEvent Event)
    where TEvent : class;

internal sealed class EnqueueListener<TEvent, TListener>(IJobQueue queue) : IEventListener<TEvent>
    where TEvent : class
{
    public Task HandleAsync(TEvent @event, CancellationToken cancellationToken) =>
        queue.DispatchAsync(new QueuedEvent<TEvent, TListener>(@event), cancellationToken: cancellationToken);
}

internal sealed class QueuedListenerHandler<TEvent, TListener>(TListener listener)
    : IJobHandler<QueuedEvent<TEvent, TListener>>
    where TEvent : class
    where TListener : class, IEventListener<TEvent>
{
    public Task HandleAsync(QueuedEvent<TEvent, TListener> job, CancellationToken cancellationToken) =>
        listener.HandleAsync(job.Event, cancellationToken);
}
