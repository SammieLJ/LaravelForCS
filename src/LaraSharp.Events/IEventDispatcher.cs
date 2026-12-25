namespace LaraSharp.Events;

/// <summary>
/// Calls the listeners of an event in this process. There is no queue, persistence or retry, so an event is lost
/// if the process stops while it is being dispatched.
/// </summary>
public interface IEventDispatcher
{
    /// <summary>
    /// Runs the listeners registered for <typeparamref name="TEvent"/> one after another, in registration order.
    /// Listeners are chosen by <typeparamref name="TEvent"/> exactly, not by the run-time type of the event.
    /// </summary>
    /// <exception cref="AggregateException">
    /// One or more listeners failed. The remaining listeners still ran; the exception holds every failure.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// The token was cancelled. Listeners that have not started do not run.
    /// </exception>
    Task DispatchAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : notnull;
}
