using LaraSharp.Events;
using LaraSharp.Queue.Prototypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LaraSharp.Queue.Tests;

public sealed class QueuedListenerTests
{
    public static TheoryData<string> Providers => QueueDatabase.Providers;

    public sealed record OrderPlaced(int OrderId);

    public abstract record Abstract;

    public sealed class Seen
    {
        public List<(string Listener, OrderPlaced Event)> Calls { get; } = [];

        public bool MailFails { get; set; }
    }

    public sealed class InProcess(Seen seen) : IEventListener<OrderPlaced>
    {
        public Task HandleAsync(OrderPlaced @event, CancellationToken cancellationToken)
        {
            seen.Calls.Add(("in-process", @event));
            return Task.CompletedTask;
        }
    }

    public sealed class SendMail(Seen seen) : IEventListener<OrderPlaced>
    {
        public Task HandleAsync(OrderPlaced @event, CancellationToken cancellationToken)
        {
            if (seen.MailFails)
            {
                throw new InvalidOperationException("away");
            }

            seen.Calls.Add(("mail", @event));
            return Task.CompletedTask;
        }
    }

    public sealed class Index(Seen seen) : IEventListener<OrderPlaced>
    {
        public Task HandleAsync(OrderPlaced @event, CancellationToken cancellationToken)
        {
            seen.Calls.Add(("index", @event));
            return Task.CompletedTask;
        }
    }

    public sealed class AbstractListener : IEventListener<Abstract>
    {
        public Task HandleAsync(Abstract @event, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private static Task<QueueDatabase> CreateAsync(string provider, Seen seen) =>
        QueueDatabase.CreateAsync(provider, services =>
        {
            services.AddSingleton(seen);
            services.AddListener<OrderPlaced, InProcess>();
            services.AddQueuedListener<OrderPlaced, SendMail>("send-mail");
            services.AddQueuedListener<OrderPlaced, SendMail>("send-mail");
            services.AddQueuedListener<OrderPlaced, Index>("index-order");
        });

    private static async Task DispatchAsync(QueueDatabase database, OrderPlaced @event)
    {
        await using var scope = database.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventDispatcher>().DispatchAsync(@event);
    }

    private static async Task DrainAsync(QueueDatabase database)
    {
        var processor = database.Services.GetRequiredService<JobProcessor>();
        while (await processor.ProcessNextAsync(CancellationToken.None))
        {
        }
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task A_queued_listener_runs_later_from_the_database(string provider)
    {
        var seen = new Seen();
        await using var database = await CreateAsync(provider, seen);

        await DispatchAsync(database, new OrderPlaced(7));

        Assert.Equal(("in-process", new OrderPlaced(7)), Assert.Single(seen.Calls));
        await database.UseAsync(async (context, _) => Assert.Equal(
            ["index-order", "send-mail"],
            await context.Set<QueuedJob>().Select(row => row.Name).OrderBy(name => name).ToListAsync()));

        await DrainAsync(database);

        Assert.Equal(
            [("in-process", new OrderPlaced(7)), ("index", new OrderPlaced(7)), ("mail", new OrderPlaced(7))],
            seen.Calls.OrderBy(call => call.Listener, StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task A_failing_queued_listener_is_retried_alone(string provider)
    {
        var seen = new Seen { MailFails = true };
        await using var database = await CreateAsync(provider, seen);
        await DispatchAsync(database, new OrderPlaced(7));

        await DrainAsync(database);
        seen.MailFails = false;
        database.Clock.Advance(TimeSpan.FromSeconds(10));
        await DrainAsync(database);

        Assert.Equal(["in-process", "index", "mail"], seen.Calls.Select(call => call.Listener));
    }

    [Fact]
    public async Task Dispatching_saves_nothing_else_of_the_caller()
    {
        await using var database = await CreateAsync("sqlite", new Seen());

        await using (var scope = database.Services.CreateAsyncScope())
        {
            scope.ServiceProvider.GetRequiredService<ShopContext>().Add(new Order());
            await scope.ServiceProvider.GetRequiredService<IEventDispatcher>().DispatchAsync(new OrderPlaced(1));
        }

        await database.UseAsync(async (context, _) => Assert.False(await context.Orders.AnyAsync()));
    }

    [Fact]
    public void Bad_registrations_are_refused()
    {
        var services = new ServiceCollection();
        services.AddQueuedListener<OrderPlaced, SendMail>("send-mail");

        Assert.Throws<InvalidOperationException>(
            () => services.AddQueuedListener<OrderPlaced, SendMail>("another-name"));
        Assert.Throws<InvalidOperationException>(
            () => services.AddQueuedListener<OrderPlaced, Index>("send-mail"));
        Assert.Throws<InvalidOperationException>(
            () => services.AddQueuedListener<Abstract, AbstractListener>("abstract"));
    }
}
