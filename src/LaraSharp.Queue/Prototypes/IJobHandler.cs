namespace LaraSharp.Queue.Prototypes;

/// <summary>
/// Does the work of one kind of job. A job may run more than once, so doing it again must be safe.
/// </summary>
/// <typeparam name="TJob">The job's data. It is saved as JSON, so keep it small and put no secrets in it.</typeparam>
public interface IJobHandler<in TJob>
    where TJob : class
{
    /// <summary>Runs the job.</summary>
    Task HandleAsync(TJob job, CancellationToken cancellationToken);
}
