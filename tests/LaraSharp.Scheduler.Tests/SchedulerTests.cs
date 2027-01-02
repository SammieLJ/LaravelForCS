using LaraSharp.Queue.Prototypes;
using LaraSharp.Queue.Tests;
using LaraSharp.Scheduler.Prototypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Xunit;

namespace LaraSharp.Scheduler.Tests;

public sealed class SchedulerTests
{
    private const string PostgresVariable = "LARASHARP_TEST_POSTGRES";

    private static readonly CancellationToken None = CancellationToken.None;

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

    public sealed record Prune(int Days);

    public sealed record Unknown;

    public sealed class PruneHandler : IJobHandler<Prune>
    {
        public Task HandleAsync(Prune job, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    public sealed class Context(DbContextOptions<Context> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.AddLaraSharpQueue().AddLaraSharpScheduler();
    }

    public sealed class OtherContext(DbContextOptions<OtherContext> options) : DbContext(options);

    private sealed class App(ServiceProvider services, TestClock clock) : IAsyncDisposable
    {
        public ServiceProvider Services => services;

        public TestClock Clock => clock;

        public ScheduleRunner<Context> Runner => services.GetRequiredService<ScheduleRunner<Context>>();

        public async Task<T> UseAsync<T>(Func<Context, Task<T>> action)
        {
            await using var scope = services.CreateAsyncScope();
            return await action(scope.ServiceProvider.GetRequiredService<Context>());
        }

        public Task<List<string>> QueuedAsync() =>
            UseAsync(context => context.Set<QueuedJob>().Select(job => job.Payload).ToListAsync());

        public async ValueTask DisposeAsync()
        {
            await UseAsync(context => context.Database.EnsureDeletedAsync());
            await services.DisposeAsync();
        }
    }

    private static string ConnectionString(string provider, string name) => provider == "postgres"
        ? new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable(PostgresVariable))
        {
            Database = name,
            Pooling = false,
        }.ConnectionString
        : $"Data Source={Path.Combine(Path.GetTempPath(), name)}.db;Pooling=False";

    private static ServiceProvider Build(
        string provider,
        string database,
        TestClock clock,
        Action<Schedule> configure,
        Dictionary<string, string?>? settings = null)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings ?? []).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton<TimeProvider>(clock);
        services.AddDbContext<Context>(options =>
        {
            if (provider == "postgres")
            {
                options.UseNpgsql(ConnectionString(provider, database));
            }
            else
            {
                options.UseSqlite(ConnectionString(provider, database));
            }
        });
        services.AddLaraSharpQueue<Context>(configuration);
        services.AddJob<Prune, PruneHandler>("prune");
        services.AddSchedule<Context>(configure);
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static async Task<App> CreateAsync(
        string provider,
        Action<Schedule> configure,
        TestClock? clock = null,
        Dictionary<string, string?>? settings = null)
    {
        clock ??= new TestClock();
        var app = new App(Build(provider, $"s_{Guid.NewGuid():N}", clock, configure, settings), clock);
        await app.UseAsync(context => context.Database.EnsureCreatedAsync());
        return app;
    }

    private static void Daily(Schedule schedule) => schedule.Job("prune", new Prune(30)).Cron("0 3 * * *");

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task A_due_task_is_queued_once(string provider)
    {
        await using var app = await CreateAsync(provider, Daily); // the clock starts at 12:00 UTC
        app.Runner.Start();
        app.Clock.Now = new(2027, 1, 2, 2, 59, 59, TimeSpan.Zero);
        await app.Runner.RunDueAsync(None);
        Assert.Empty(await app.QueuedAsync());

        app.Clock.Now = new(2027, 1, 2, 3, 0, 0, TimeSpan.Zero);
        await app.Runner.RunDueAsync(None);
        await app.Runner.RunDueAsync(None);

        Assert.Equal("""{"days":30}""", Assert.Single(await app.QueuedAsync()));
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task Two_instances_queue_a_run_once(string provider)
    {
        var database = $"s_{Guid.NewGuid():N}";
        var clock = new TestClock();
        await using var first = new App(Build(provider, database, clock, Daily), clock);
        await first.UseAsync(context => context.Database.EnsureCreatedAsync());
        await using var second = Build(provider, database, clock, Daily);
        var other = second.GetRequiredService<ScheduleRunner<Context>>();
        first.Runner.Start();
        other.Start();

        for (var day = 2; day < 5; day++)
        {
            clock.Now = new(2027, 1, day, 3, 0, 0, TimeSpan.Zero);
            await Task.WhenAll(
                Task.Run(() => first.Runner.RunDueAsync(None)),
                Task.Run(() => other.RunDueAsync(None)));
        }

        Assert.Equal(3, (await first.QueuedAsync()).Count);
    }

    [Fact]
    public async Task Missed_runs_are_skipped_and_old_records_removed()
    {
        await using var app = await CreateAsync("sqlite", Daily);
        app.Runner.Start();

        app.Clock.Now = new(2027, 1, 2, 3, 0, 0, TimeSpan.Zero);
        await app.Runner.RunDueAsync(None);
        app.Clock.Now = new(2027, 1, 20, 12, 0, 0, TimeSpan.Zero);
        app.Runner.Start(); // as after a restart
        await app.Runner.RunDueAsync(None);
        Assert.Single(await app.QueuedAsync());

        app.Clock.Now = new(2027, 1, 21, 3, 0, 0, TimeSpan.Zero);
        await app.Runner.RunDueAsync(None);

        Assert.Equal(2, (await app.QueuedAsync()).Count);
        Assert.Equal(1, await app.UseAsync(context => context.Set<ScheduledRun>().CountAsync()));
    }

    [Theory]
    // Paris skips 02:00 to 03:00 on 28 March 2027: the 02:30 run happens at 03:00, which is 01:00 UTC.
    [InlineData("2027-03-27T12:00:00Z", "2027-03-28T01:00:00Z", "2027-03-29T00:30:00Z")]
    // It repeats 02:00 to 03:00 on 31 October 2027: 02:30 runs once, the first time.
    [InlineData("2027-10-30T12:00:00Z", "2027-10-31T00:30:00Z", "2027-11-01T01:30:00Z")]
    public void Daylight_saving_follows_the_time_zone(string from, string first, string second)
    {
        var schedule = new Schedule();
        var task = schedule.Job("night", new Prune(1));
        task.Cron("30 2 * * *", TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris"));

        var one = task.NextAfter(DateTimeOffset.Parse(from, System.Globalization.CultureInfo.InvariantCulture));
        var two = task.NextAfter(one!.Value);

        Assert.Equal(DateTimeOffset.Parse(first, System.Globalization.CultureInfo.InvariantCulture), one);
        Assert.Equal(DateTimeOffset.Parse(second, System.Globalization.CultureInfo.InvariantCulture), two);
    }

    [Fact]
    public async Task The_hosted_service_queues_when_the_time_comes()
    {
        await using var app = await CreateAsync(
            "sqlite", schedule => schedule.Job("often", new Prune(1)).Cron("* * * * *"));
        var service = Assert.Single(
            app.Services.GetServices<IHostedService>().OfType<SchedulerService<Context>>());

        await service.StartAsync(None);
        for (var tries = 0; tries < 300 && (await app.QueuedAsync()).Count == 0; tries++)
        {
            app.Clock.Advance(TimeSpan.FromMinutes(1));
            await Task.Delay(100);
        }

        await service.StopAsync(None).WaitAsync(TimeSpan.FromSeconds(30));

        Assert.NotEmpty(await app.QueuedAsync());
    }

    [Theory]
    [InlineData("Scheduler:Enabled", "False")]
    [InlineData("LaraSharp:RouteListFile", "routes.json")]
    public async Task Nothing_is_scheduled_when_switched_off_or_listing_routes(string setting, string value)
    {
        await using var app = await CreateAsync("sqlite", Daily, settings: new() { [setting] = value });
        var service = Assert.Single(
            app.Services.GetServices<IHostedService>().OfType<SchedulerService<Context>>());

        await service.StartAsync(None);

        Assert.Null(service.ExecuteTask);
    }

    [Fact]
    public async Task A_job_that_is_not_registered_stops_the_start()
    {
        await using var app = await CreateAsync(
            "sqlite", schedule => schedule.Job("unknown", new Unknown()).Cron("0 3 * * *"));
        var service = Assert.Single(
            app.Services.GetServices<IHostedService>().OfType<SchedulerService<Context>>());

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.StartAsync(None));
    }

    [Fact]
    public void Bad_schedules_are_refused()
    {
        var services = new ServiceCollection();
        services.AddSchedule<Context>(Daily);

        Assert.Throws<InvalidOperationException>(() => services.AddSchedule<Context>(Daily));
        Assert.Throws<InvalidOperationException>(
            () => services.AddSchedule<Context>(s => s.Job("no-time", new Prune(1))));
        Assert.Throws<InvalidOperationException>(
            () => services.AddSchedule<OtherContext>(s => s.Job("other", new Prune(1)).Cron("0 3 * * *")));
        Assert.ThrowsAny<FormatException>(
            () => services.AddSchedule<Context>(s => s.Job("bad", new Prune(1)).Cron("every day")));
        Assert.Throws<ArgumentException>(
            () => services.AddSchedule<Context>(s => s.Job("never", new Prune(1)).Cron("0 0 30 2 *")));
    }
}
