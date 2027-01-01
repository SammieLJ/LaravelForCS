using LaraSharp.Queue.Prototypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace LaraSharp.Queue.Tests;

public sealed record Work(int Number);

public sealed class WorkHandler : IJobHandler<Work>
{
    public Task HandleAsync(Work job, CancellationToken cancellationToken) => Task.CompletedTask;
}

public sealed class Order
{
    public int Id { get; set; }
}

public sealed class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddLaraSharpQueue();
}

public sealed class TestClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;

    private readonly List<ManualTimer> _timers = [];

    /// <summary>Moves the clock and fires the timers that fall due.</summary>
    public void Advance(TimeSpan by)
    {
        Now += by;
        ManualTimer[] due;
        lock (_timers)
        {
            due = [.. _timers.Where(timer => timer.Due <= Now)];
        }

        foreach (var timer in due)
        {
            timer.Fire();
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ManualTimer(this, callback, state);
        lock (_timers)
        {
            _timers.Add(timer);
        }

        timer.Change(dueTime, period);
        return timer;
    }

    private sealed class ManualTimer(TestClock clock, TimerCallback callback, object? state) : ITimer
    {
        public DateTimeOffset? Due { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            Due = dueTime == Timeout.InfiniteTimeSpan ? null : clock.Now + dueTime;
            return true;
        }

        public void Fire()
        {
            Due = null;
            callback(state);
        }

        public void Dispose()
        {
            lock (clock._timers)
            {
                clock._timers.Remove(this);
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}

/// <summary>A new, empty database that is deleted on disposal.</summary>
internal sealed class QueueDatabase : IAsyncDisposable
{
    private const string PostgresVariable = "LARASHARP_TEST_POSTGRES";

    private QueueDatabase(ServiceProvider services, TestClock clock)
    {
        Services = services;
        Clock = clock;
    }

    public ServiceProvider Services { get; }

    public TestClock Clock { get; }

    public IJobStore Store => Services.GetRequiredService<IJobStore>();

    // SQLite always runs. PostgreSQL runs when a server connection string is provided, as in CI.
    public static TheoryData<string> Providers
    {
        get
        {
            var providers = new TheoryData<string> { "sqlite" };
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable(PostgresVariable)))
            {
                providers.Add("postgres");
            }

            return providers;
        }
    }

    public static async Task<QueueDatabase> CreateAsync(
        string provider,
        Action<IServiceCollection>? configure = null,
        Dictionary<string, string?>? settings = null)
    {
        var name = $"q_{Guid.NewGuid():N}";
        var connectionString = provider == "postgres"
            ? new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable(PostgresVariable))
            {
                Database = name,
                Pooling = false,
            }.ConnectionString
            : $"Data Source={Path.Combine(Path.GetTempPath(), name)}.db;Pooling=False";

        var clock = new TestClock();
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(clock);
        services.AddDbContext<ShopContext>(options =>
        {
            if (provider == "postgres")
            {
                options.UseNpgsql(connectionString);
            }
            else
            {
                options.UseSqlite(connectionString);
            }
        });
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings ?? []).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLaraSharpQueue<ShopContext>(configuration);
        services.AddJob<Work, WorkHandler>("work");
        configure?.Invoke(services);

        var database = new QueueDatabase(services.BuildServiceProvider(validateScopes: true), clock);
        await database.UseAsync((context, _) => context.Database.EnsureCreatedAsync());
        return database;
    }

    /// <summary>Runs an action with a new scope, as one request would.</summary>
    public async Task UseAsync(Func<ShopContext, IJobQueue, Task> action)
    {
        await using var scope = Services.CreateAsyncScope();
        await action(
            scope.ServiceProvider.GetRequiredService<ShopContext>(),
            scope.ServiceProvider.GetRequiredService<IJobQueue>());
    }

    public async ValueTask DisposeAsync()
    {
        await UseAsync((context, _) => context.Database.EnsureDeletedAsync());
        await Services.DisposeAsync();
    }
}
