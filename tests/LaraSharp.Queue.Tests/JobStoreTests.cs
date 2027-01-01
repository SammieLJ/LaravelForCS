using System.Collections.Concurrent;
using LaraSharp.Queue.Prototypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LaraSharp.Queue.Tests;

public sealed class JobStoreTests
{
    private static readonly TimeSpan Lease = TimeSpan.FromMinutes(5);

    private static readonly CancellationToken None = CancellationToken.None;

    public static TheoryData<string> Providers => QueueDatabase.Providers;

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task An_added_job_is_saved_with_the_callers_changes(string provider)
    {
        await using var database = await QueueDatabase.CreateAsync(provider);

        await database.UseAsync(async (context, queue) =>
        {
            context.Add(new Order());
            queue.Add(new Work(1));
            Assert.Null(await database.Store.ClaimAsync(Lease, None));

            await context.SaveChangesAsync();
        });

        var job = await database.Store.ClaimAsync(Lease, None);
        Assert.NotNull(job);
        Assert.Equal("work", job.Name);
        Assert.Equal("""{"number":1}""", job.Payload);
        Assert.Equal(1, job.Attempts);
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task A_rolled_back_change_takes_the_job_with_it(string provider)
    {
        await using var database = await QueueDatabase.CreateAsync(provider);

        await database.UseAsync(async (context, queue) =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync();
            context.Add(new Order());
            queue.Add(new Work(1));
            await context.SaveChangesAsync();
            await transaction.RollbackAsync();
        });

        Assert.Null(await database.Store.ClaimAsync(Lease, None));
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task Dispatch_saves_the_job_and_nothing_else(string provider)
    {
        await using var database = await QueueDatabase.CreateAsync(provider);

        await database.UseAsync(async (context, queue) =>
        {
            context.Add(new Order());
            await queue.DispatchAsync(new Work(1));
        });

        Assert.NotNull(await database.Store.ClaimAsync(Lease, None));
        await database.UseAsync(async (context, _) => Assert.False(await context.Orders.AnyAsync()));
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task Jobs_are_claimed_oldest_first_and_only_when_due(string provider)
    {
        await using var database = await QueueDatabase.CreateAsync(provider);
        await database.UseAsync(async (_, queue) =>
        {
            await queue.DispatchAsync(new Work(1), TimeSpan.FromMinutes(1));
            await queue.DispatchAsync(new Work(2));
        });

        Assert.Equal("""{"number":2}""", (await database.Store.ClaimAsync(Lease, None))?.Payload);
        Assert.Null(await database.Store.ClaimAsync(Lease, None));

        database.Clock.Now += TimeSpan.FromMinutes(1);

        Assert.Equal("""{"number":1}""", (await database.Store.ClaimAsync(Lease, None))?.Payload);
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task A_job_returns_when_its_lease_ends_and_the_old_claim_cannot_remove_it(string provider)
    {
        await using var database = await QueueDatabase.CreateAsync(provider);
        await database.UseAsync((_, queue) => queue.DispatchAsync(new Work(1)));
        var first = await database.Store.ClaimAsync(Lease, None);
        Assert.NotNull(first);

        database.Clock.Now += Lease - TimeSpan.FromMilliseconds(1);
        Assert.Null(await database.Store.ClaimAsync(Lease, None));

        database.Clock.Now += TimeSpan.FromMilliseconds(1);
        var second = await database.Store.ClaimAsync(Lease, None);

        Assert.NotNull(second);
        Assert.Equal(first.Id, second.Id);
        Assert.Equal(2, second.Attempts);
        Assert.False(await database.Store.CompleteAsync(first, None));
        Assert.True(await database.Store.CompleteAsync(second, None));
        database.Clock.Now += Lease;
        Assert.Null(await database.Store.ClaimAsync(Lease, None));
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task Two_workers_never_hold_the_same_job(string provider)
    {
        await using var database = await QueueDatabase.CreateAsync(provider);
        await database.UseAsync(async (context, queue) =>
        {
            for (var number = 0; number < 60; number++)
            {
                queue.Add(new Work(number));
            }

            await context.SaveChangesAsync();
        });
        var claimed = new ConcurrentBag<long>();

        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(async () =>
        {
            while (await database.Store.ClaimAsync(Lease, None) is { } job)
            {
                claimed.Add(job.Id);
            }
        })));

        Assert.Equal(60, claimed.Count);
        Assert.Equal(60, claimed.Distinct().Count());
    }

    [Fact]
    public async Task A_negative_delay_is_refused()
    {
        await using var database = await QueueDatabase.CreateAsync("sqlite");

        await database.UseAsync((_, queue) =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => queue.Add(new Work(1), TimeSpan.FromSeconds(-1)));
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task A_context_without_the_job_table_is_explained()
    {
        var services = new ServiceCollection();
        services.AddDbContext<PlainContext>(options => options.UseSqlite("Data Source=:memory:"));
        services.AddLaraSharpQueue<PlainContext>(new ConfigurationBuilder().Build());
        services.AddJob<Work, WorkHandler>("work");
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var error = Assert.Throws<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<IJobQueue>().Add(new Work(1)));

        Assert.Contains("AddLaraSharpQueue", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Settings_come_from_the_Queue_section()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Queue:MaxPayloadBytes"] = "10" })
            .Build();
        var services = new ServiceCollection();
        services.AddLaraSharpQueue<PlainContext>(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.Equal(
            10,
            provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<QueueOptions>>().Value.MaxPayloadBytes);
    }

    [Fact]
    public void Only_one_context_can_hold_the_queue()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();
        services.AddLaraSharpQueue<PlainContext>(configuration);
        services.AddLaraSharpQueue<PlainContext>(configuration);

        Assert.Throws<InvalidOperationException>(() => services.AddLaraSharpQueue<ShopContext>(configuration));
    }

    public sealed class PlainContext(DbContextOptions<PlainContext> options) : DbContext(options);
}
