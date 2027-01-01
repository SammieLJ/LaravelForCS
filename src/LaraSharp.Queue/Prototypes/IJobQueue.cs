namespace LaraSharp.Queue.Prototypes;

/// <summary>Puts jobs in the queue. Register it with <c>AddLaraSharpQueue&lt;TContext&gt;</c>.</summary>
public interface IJobQueue
{
    /// <summary>
    /// Adds a job to the application's <c>DbContext</c> of the current scope. Nothing is saved yet: the job is saved
    /// by the caller's next <c>SaveChanges</c>, together with the other changes, and is discarded with them if that
    /// fails or the transaction is rolled back.
    /// </summary>
    /// <param name="job">A registered job.</param>
    /// <param name="delay">How long to wait, from now, before the job may run.</param>
    void Add<TJob>(TJob job, TimeSpan? delay = null)
        where TJob : class;

    /// <summary>
    /// Saves a job at once, with a <c>DbContext</c> of its own, so nothing else the caller has changed is saved.
    /// Use <see cref="Add{TJob}"/> when the job belongs to a data change.
    /// </summary>
    /// <param name="job">A registered job.</param>
    /// <param name="delay">How long to wait, from now, before the job may run.</param>
    /// <param name="cancellationToken">Cancels the save.</param>
    Task DispatchAsync<TJob>(TJob job, TimeSpan? delay = null, CancellationToken cancellationToken = default)
        where TJob : class;
}
