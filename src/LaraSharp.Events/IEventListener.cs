namespace LaraSharp.Events;

/// <summary>Reacts to events of one type.</summary>
/// <typeparam name="TEvent">The event type.</typeparam>
public interface IEventListener<in TEvent>
    where TEvent : notnull
{
    /// <summary>Handles one event.</summary>
    Task HandleAsync(TEvent @event, CancellationToken cancellationToken);
}
