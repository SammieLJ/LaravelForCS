using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LaraSharp.Queue.Prototypes;

/// <summary>A job held by one worker until <see cref="LeaseId"/>'s lease ends.</summary>
internal sealed record ClaimedJob(long Id, Guid LeaseId, string Name, string Payload, int Attempts);

/// <summary>What a worker does with the job table. Every call uses a scope of its own.</summary>
internal interface IJobStore
{
    /// <summary>Takes the oldest job that is due and free, or returns null when there is none.</summary>
    Task<ClaimedJob?> ClaimAsync(TimeSpan lease, CancellationToken cancellationToken);

    /// <summary>Removes a finished job. False when the claim no longer holds it.</summary>
    Task<bool> CompleteAsync(ClaimedJob job, CancellationToken cancellationToken);

    /// <summary>
    /// Gives a job back, to run after <paramref name="delay"/>. With <paramref name="giveAttemptBack"/> the claim does
    /// not count as an attempt. False when the claim no longer holds the job.
    /// </summary>
    Task<bool> ReleaseAsync(ClaimedJob job, TimeSpan delay, bool giveAttemptBack, CancellationToken cancellationToken);

    /// <summary>Keeps a job as failed. False when the claim no longer holds it.</summary>
    Task<bool> FailAsync(ClaimedJob job, string errorType, string errorMessage, CancellationToken cancellationToken);
}

internal sealed class JobStore<TContext>(IServiceScopeFactory scopes, TimeProvider time) : IJobStore
    where TContext : DbContext
{
    public async Task<ClaimedJob?> ClaimAsync(TimeSpan lease, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(lease, TimeSpan.Zero);
        await using var scope = scopes.CreateAsyncScope();
        var jobs = JobQueue<TContext>.Jobs(scope.ServiceProvider.GetRequiredService<TContext>());

        while (true)
        {
            var now = time.GetUtcNow();
            var nowMs = now.ToUnixTimeMilliseconds();
            var until = now.Add(lease).ToUnixTimeMilliseconds();
            var candidates = await Free(jobs, nowMs)
                .OrderBy(job => job.AvailableAt)
                .ThenBy(job => job.Id)
                .Select(job => job.Id)
                .Take(10)
                .ToListAsync(cancellationToken);
            if (candidates.Count == 0)
            {
                return null;
            }

            foreach (var id in candidates)
            {
                // One statement checks that the job is still free and takes it, so only one worker can succeed.
                var leaseId = Guid.NewGuid();
                var taken = await Free(jobs, nowMs)
                    .Where(job => job.Id == id)
                    .ExecuteUpdateAsync(
                        set => set
                            .SetProperty(job => job.LeaseId, leaseId)
                            .SetProperty(job => job.LeasedUntil, until)
                            .SetProperty(job => job.Attempts, job => job.Attempts + 1),
                        cancellationToken);
                if (taken == 1)
                {
                    return await jobs.AsNoTracking()
                        .Where(job => job.Id == id)
                        .Select(job => new ClaimedJob(job.Id, leaseId, job.Name, job.Payload, job.Attempts))
                        .SingleAsync(cancellationToken);
                }
            }

            // Other workers took all of them; look again.
        }
    }

    public async Task<bool> CompleteAsync(ClaimedJob job, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);
        await using var scope = scopes.CreateAsyncScope();
        return await Held(scope, job).ExecuteDeleteAsync(cancellationToken) == 1;
    }

    public async Task<bool> ReleaseAsync(
        ClaimedJob job,
        TimeSpan delay,
        bool giveAttemptBack,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);
        await using var scope = scopes.CreateAsyncScope();
        var availableAt = time.GetUtcNow().Add(delay).ToUnixTimeMilliseconds();
        var back = giveAttemptBack ? 1 : 0;
        return await Held(scope, job).ExecuteUpdateAsync(
            set => set
                .SetProperty(row => row.LeaseId, (Guid?)null)
                .SetProperty(row => row.LeasedUntil, (long?)null)
                .SetProperty(row => row.AvailableAt, availableAt)
                .SetProperty(row => row.Attempts, row => row.Attempts - back),
            cancellationToken) == 1;
    }

    public async Task<bool> FailAsync(
        ClaimedJob job,
        string errorType,
        string errorMessage,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);
        await using var scope = scopes.CreateAsyncScope();
        long? failedAt = time.GetUtcNow().ToUnixTimeMilliseconds();
        var type = Fit(errorType, 200);
        var message = Fit(errorMessage, 2000);
        return await Held(scope, job).ExecuteUpdateAsync(
            set => set
                .SetProperty(row => row.LeaseId, (Guid?)null)
                .SetProperty(row => row.LeasedUntil, (long?)null)
                .SetProperty(row => row.FailedAt, failedAt)
                .SetProperty(row => row.ErrorType, type)
                .SetProperty(row => row.ErrorMessage, message),
            cancellationToken) == 1;
    }

    /// <summary>The job's row, only while this claim still holds it.</summary>
    private static IQueryable<QueuedJob> Held(AsyncServiceScope scope, ClaimedJob job)
    {
        var id = job.Id;
        var leaseId = (Guid?)job.LeaseId;
        return JobQueue<TContext>.Jobs(scope.ServiceProvider.GetRequiredService<TContext>())
            .Where(row => row.Id == id && row.LeaseId == leaseId);
    }

    // PostgreSQL stores no NUL characters, and half of a surrogate pair is not text.
    private static string Fit(string text, int length)
    {
        var clean = text.Replace("\0", string.Empty, StringComparison.Ordinal);
        if (clean.Length <= length)
        {
            return clean;
        }

        return clean[..(char.IsHighSurrogate(clean[length - 1]) ? length - 1 : length)];
    }

    private static IQueryable<QueuedJob> Free(DbSet<QueuedJob> jobs, long now) =>
        jobs.Where(job => job.FailedAt == null
            && job.AvailableAt <= now
            && (job.LeasedUntil == null || job.LeasedUntil <= now));
}
