using LaraSharp.Queue.Prototypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LaraSharp.Scheduler.Prototypes;

/// <summary>Knows when each task is next due and queues those that are.</summary>
internal sealed class ScheduleRunner<TContext>(
    IEnumerable<ScheduledJob> jobs,
    IServiceScopeFactory scopes,
    TimeProvider time)
    where TContext : DbContext
{
    private static readonly TimeSpan HistoryKept = TimeSpan.FromDays(7);

    private static readonly TimeSpan LongestWait = TimeSpan.FromMinutes(1);

    private readonly ScheduledJob[] _jobs = [.. jobs];

    private readonly Dictionary<ScheduledJob, DateTimeOffset> _next = [];

    /// <summary>Plans the first run of every task after now: runs missed earlier are skipped.</summary>
    public void Start()
    {
        _next.Clear();
        foreach (var job in _jobs)
        {
            Plan(job, time.GetUtcNow());
        }
    }

    /// <summary>How long to sleep. Never so long that a changed clock goes unnoticed.</summary>
    public TimeSpan UntilNext()
    {
        var wait = _next.Count == 0 ? LongestWait : _next.Values.Min() - time.GetUtcNow();
        return wait > LongestWait ? LongestWait : wait < TimeSpan.Zero ? TimeSpan.Zero : wait;
    }

    /// <summary>Queues every task that is due. One that cannot be saved stays due.</summary>
    public async Task RunDueAsync(CancellationToken cancellationToken)
    {
        foreach (var job in _jobs)
        {
            var now = time.GetUtcNow();
            if (_next.TryGetValue(job, out var due) && due <= now)
            {
                await QueueAsync(job, due.ToUnixTimeMilliseconds(), cancellationToken);
                Plan(job, now);
            }
        }
    }

    private void Plan(ScheduledJob job, DateTimeOffset after)
    {
        if (job.NextAfter(after) is { } next)
        {
            _next[job] = next;
        }
        else
        {
            _next.Remove(job);
        }
    }

    private async Task QueueAsync(ScheduledJob job, long dueAt, CancellationToken cancellationToken)
    {
        var name = job.Name;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<TContext>();
            context.Add(new ScheduledRun { Task = name, DueAt = dueAt });
            scope.ServiceProvider.GetRequiredService<IJobQueue>().Add(job.Data);

            // One save: the run and its job are stored together, or neither is.
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (await IsQueuedAsync(name, dueAt, cancellationToken))
            {
                return; // Another instance was first.
            }

            throw;
        }

        var oldest = dueAt - (long)HistoryKept.TotalMilliseconds;
        await using var cleanup = scopes.CreateAsyncScope();
        await cleanup.ServiceProvider.GetRequiredService<TContext>().Set<ScheduledRun>()
            .Where(run => run.Task == name && run.DueAt < oldest)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private async Task<bool> IsQueuedAsync(string name, long dueAt, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TContext>().Set<ScheduledRun>()
            .AnyAsync(run => run.Task == name && run.DueAt == dueAt, cancellationToken);
    }
}
