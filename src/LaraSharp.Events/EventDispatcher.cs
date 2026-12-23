using Microsoft.Extensions.DependencyInjection;

namespace LaraSharp.Events;

internal sealed class EventDispatcher(IServiceProvider services) : IEventDispatcher
{
    public async Task DispatchAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : notnull
    {
        ArgumentNullException.ThrowIfNull(@event);
        cancellationToken.ThrowIfCancellationRequested();

        List<Exception>? failures = null;
        foreach (var listener in services.GetServices<IEventListener<TEvent>>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await listener.HandleAsync(@event, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                (failures ??= []).Add(exception);
            }
        }

        if (failures is not null)
        {
            throw new AggregateException($"Listeners of {typeof(TEvent).Name} failed.", failures);
        }
    }
}
