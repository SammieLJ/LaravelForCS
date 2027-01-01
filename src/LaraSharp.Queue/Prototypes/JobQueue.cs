using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LaraSharp.Queue.Prototypes;

internal sealed class JobQueue<TContext>(
    TContext context,
    JobSerializer serializer,
    IServiceScopeFactory scopes,
    TimeProvider time) : IJobQueue
    where TContext : DbContext
{
    public void Add<TJob>(TJob job, TimeSpan? delay = null)
        where TJob : class => Jobs(context).Add(CreateRow(job, delay));

    public async Task DispatchAsync<TJob>(
        TJob job,
        TimeSpan? delay = null,
        CancellationToken cancellationToken = default)
        where TJob : class
    {
        var row = CreateRow(job, delay);
        await using var scope = scopes.CreateAsyncScope();
        var own = scope.ServiceProvider.GetRequiredService<TContext>();
        Jobs(own).Add(row);
        await own.SaveChangesAsync(cancellationToken);
    }

    internal static DbSet<QueuedJob> Jobs(TContext context) =>
        context.Model.FindEntityType(typeof(QueuedJob)) is null
            ? throw new InvalidOperationException(
                $"{typeof(TContext).Name} has no job table. Call modelBuilder.AddLaraSharpQueue() in OnModelCreating.")
            : context.Set<QueuedJob>();

    private QueuedJob CreateRow(object job, TimeSpan? delay)
    {
        var wait = delay ?? TimeSpan.Zero;
        ArgumentOutOfRangeException.ThrowIfLessThan(wait, TimeSpan.Zero, nameof(delay));
        var (name, payload) = serializer.Serialize(job);
        var now = time.GetUtcNow();
        return new QueuedJob
        {
            Name = name,
            Payload = payload,
            CreatedAt = now.ToUnixTimeMilliseconds(),
            AvailableAt = now.Add(wait).ToUnixTimeMilliseconds(),
        };
    }
}
