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
        var jobs = JobQueue<TContext>.Jobs(scope.ServiceProvider.GetRequiredService<TContext>());
        var id = job.Id;
        var leaseId = (Guid?)job.LeaseId;
        return await jobs
            .Where(row => row.Id == id && row.LeaseId == leaseId)
            .ExecuteDeleteAsync(cancellationToken) == 1;
    }

    private static IQueryable<QueuedJob> Free(DbSet<QueuedJob> jobs, long now) =>
        jobs.Where(job => job.FailedAt == null
            && job.AvailableAt <= now
            && (job.LeasedUntil == null || job.LeasedUntil <= now));
}
