using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LaraSharp.Queue.Prototypes;

/// <summary>Takes one job, runs it and records what happened.</summary>
internal sealed class JobProcessor(
    IJobStore store,
    JobSerializer serializer,
    JobRunner runner,
    IOptions<QueueOptions> options,
    TimeProvider time,
    ILogger<JobProcessor> logger)
{
    private const int LongestRetryDelaySeconds = 3600;

    /// <summary>Returns false when there was no job to run.</summary>
    public async Task<bool> ProcessNextAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        var job = await store.ClaimAsync(TimeSpan.FromSeconds(settings.LeaseSeconds), stoppingToken);
        if (job is null)
        {
            return false;
        }

        // A job that takes the process down is never reported as failed, only claimed again.
        if (job.Attempts > settings.MaxAttempts)
        {
            await FailAsync(job, "AbandonedJob", "The job was started the allowed number of times and never ended.");
            return true;
        }

        JobRegistration registration;
        object data;
        try
        {
            (registration, data) = serializer.Deserialize(job.Name, job.Payload);
        }
        catch (JobPayloadException exception)
        {
            // It would fail the same way again, so there is no second attempt.
            logger.LogError(exception, "Job {JobId} cannot be read.", job.Id);
            await FailAsync(job, exception.GetType().FullName!, exception.Message);
            return true;
        }

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(settings.TimeoutSeconds), time);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, stoppingToken);
        try
        {
            await runner.RunAsync(registration, data, linked.Token);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The application is stopping. This is not the job's fault, so it does not cost an attempt.
            await store.ReleaseAsync(job, TimeSpan.Zero, giveAttemptBack: true, CancellationToken.None);
            return true;
        }
#pragma warning disable CA1031 // Whatever a handler throws is a failed attempt.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            var error = exception is OperationCanceledException && timeout.IsCancellationRequested
                ? new TimeoutException($"The job ran longer than {settings.TimeoutSeconds} seconds.", exception)
                : exception;
            await RetryOrFailAsync(job, registration.Name, error);
            return true;
        }

        // The work is done, so it is removed even while the application stops.
        if (!await store.CompleteAsync(job, CancellationToken.None))
        {
            logger.LogWarning("Job {JobId} outlived its lease and may run again.", job.Id);
        }

        return true;
    }

    private async Task RetryOrFailAsync(ClaimedJob job, string name, Exception error)
    {
        var settings = options.Value;
        if (job.Attempts >= settings.MaxAttempts)
        {
            logger.LogError(error, "Job {JobId} ({Job}) failed for the last time.", job.Id, name);
            await FailAsync(job, error.GetType().FullName!, error.Message);
            return;
        }

        var seconds = Math.Min(
            settings.RetryDelaySeconds * Math.Pow(2, job.Attempts - 1),
            LongestRetryDelaySeconds);
        logger.LogWarning(
            error, "Job {JobId} ({Job}) failed, attempt {Attempt}; it will run again.", job.Id, name, job.Attempts);
        await store.ReleaseAsync(job, TimeSpan.FromSeconds(seconds), giveAttemptBack: false, CancellationToken.None);
    }

    private Task FailAsync(ClaimedJob job, string errorType, string errorMessage) =>
        store.FailAsync(job, errorType, errorMessage, CancellationToken.None);
}
