using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LaraSharp.Events.Tests;

public sealed class EventDispatcherTests
{
    private sealed record PostPublished(string Title);

    private sealed record Unheard;

    private sealed class Log
    {
        public List<string> Entries { get; } = [];
    }

    private sealed class ScopeMarker
    {
        public Guid Id { get; } = Guid.NewGuid();
    }

    private sealed class First(Log log) : IEventListener<PostPublished>
    {
        public async Task HandleAsync(PostPublished @event, CancellationToken cancellationToken)
        {
            // Yields, so a dispatcher that did not await would let the second listener finish first.
            await Task.Delay(20, cancellationToken);
            log.Entries.Add($"first:{@event.Title}");
        }
    }

    private sealed class Second(Log log) : IEventListener<PostPublished>
    {
        public Task HandleAsync(PostPublished @event, CancellationToken cancellationToken)
        {
            log.Entries.Add($"second:{@event.Title}");
            return Task.CompletedTask;
        }
    }

    private sealed class FailsOne : IEventListener<PostPublished>
    {
        public Task HandleAsync(PostPublished @event, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("one");
    }

    private sealed class FailsTwo : IEventListener<PostPublished>
    {
        public async Task HandleAsync(PostPublished @event, CancellationToken cancellationToken)
        {
            await Task.Yield();
            throw new ArgumentException("two");
        }
    }

    private sealed class Cancels(CancellationTokenSource source) : IEventListener<PostPublished>
    {
        public Task HandleAsync(PostPublished @event, CancellationToken cancellationToken)
        {
            source.Cancel();
            cancellationToken.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }
    }

    private sealed class UsesScope(Log log, ScopeMarker marker) : IEventListener<PostPublished>
    {
        public Task HandleAsync(PostPublished @event, CancellationToken cancellationToken)
        {
            log.Entries.Add(marker.Id.ToString());
            return Task.CompletedTask;
        }
    }

    private static ServiceProvider Build(Action<IServiceCollection> configure)
    {
        var services = new ServiceCollection();
        services.AddSingleton<Log>();
        services.AddScoped<ScopeMarker>();
        services.AddLaraSharpEvents();
        configure(services);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    private static async Task DispatchAsync(ServiceProvider provider, CancellationToken cancellationToken = default)
    {
        await using var scope = provider.CreateAsyncScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IEventDispatcher>();
        await dispatcher.DispatchAsync(new PostPublished("hello"), cancellationToken);
    }

    [Fact]
    public async Task Listeners_run_one_after_another_in_registration_order()
    {
        await using var provider = Build(services => services
            .AddListener<PostPublished, First>()
            .AddListener<PostPublished, Second>());

        await DispatchAsync(provider);

        Assert.Equal(["first:hello", "second:hello"], provider.GetRequiredService<Log>().Entries);
    }

    [Fact]
    public async Task Adding_the_same_listener_twice_runs_it_once()
    {
        await using var provider = Build(services => services
            .AddListener<PostPublished, Second>()
            .AddListener<PostPublished, Second>());

        await DispatchAsync(provider);

        Assert.Single(provider.GetRequiredService<Log>().Entries);
    }

    [Fact]
    public async Task Listeners_share_the_callers_scope()
    {
        await using var provider = Build(services => services.AddListener<PostPublished, UsesScope>());
        var log = provider.GetRequiredService<Log>();

        await using var scope = provider.CreateAsyncScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IEventDispatcher>();
        await dispatcher.DispatchAsync(new PostPublished("a"));
        await DispatchAsync(provider);

        Assert.Equal(scope.ServiceProvider.GetRequiredService<ScopeMarker>().Id.ToString(), log.Entries[0]);
        Assert.NotEqual(log.Entries[0], log.Entries[1]);
    }

    [Fact]
    public async Task A_failing_listener_does_not_stop_the_others_and_all_failures_are_reported()
    {
        await using var provider = Build(services => services
            .AddListener<PostPublished, FailsOne>()
            .AddListener<PostPublished, Second>()
            .AddListener<PostPublished, FailsTwo>());

        var exception = await Assert.ThrowsAsync<AggregateException>(() => DispatchAsync(provider));

        Assert.Equal(["one", "two"], exception.InnerExceptions.Select(inner => inner.Message).ToArray());
        Assert.Equal(["second:hello"], provider.GetRequiredService<Log>().Entries);
    }

    [Fact]
    public async Task No_listener_is_not_an_error()
    {
        await using var provider = Build(_ => { });
        await using var scope = provider.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IEventDispatcher>().DispatchAsync(new Unheard());
    }

    [Fact]
    public async Task A_cancelled_token_runs_nothing()
    {
        await using var provider = Build(services => services.AddListener<PostPublished, Second>());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => DispatchAsync(provider, new CancellationToken(canceled: true)));

        Assert.Empty(provider.GetRequiredService<Log>().Entries);
    }

    [Fact]
    public async Task Cancellation_during_dispatch_stops_the_remaining_listeners()
    {
        using var source = new CancellationTokenSource();
        await using var provider = Build(services => services
            .AddSingleton(source)
            .AddListener<PostPublished, Cancels>()
            .AddListener<PostPublished, Second>());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => DispatchAsync(provider, source.Token));

        Assert.Empty(provider.GetRequiredService<Log>().Entries);
    }

    [Fact]
    public async Task Null_arguments_are_rejected()
    {
        await using var provider = Build(_ => { });
        await using var scope = provider.CreateAsyncScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IEventDispatcher>();

        await Assert.ThrowsAsync<ArgumentNullException>(() => dispatcher.DispatchAsync<PostPublished>(null!));
        Assert.Throws<ArgumentNullException>(() => EventExtensions.AddLaraSharpEvents(null!));
    }
}
