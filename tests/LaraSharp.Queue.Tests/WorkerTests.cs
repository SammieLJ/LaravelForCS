using LaraSharp.Queue.Prototypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace LaraSharp.Queue.Tests;

public sealed class WorkerTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    public static TheoryData<string> Providers => QueueDatabase.Providers;

    public sealed record Probe(int Number);

    public sealed class Behaviour
    {
        public Func<CancellationToken, Task> Run { get; set; } = _ => Task.CompletedTask;

        public int Runs { get; set; }

        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public sealed class ProbeHandler(Behaviour behaviour) : IJobHandler<Probe>
    {
        public Task HandleAsync(Probe job, CancellationToken cancellationToken)
        {
            behaviour.Runs++;
            behaviour.Started.TrySetResult();
            return behaviour.Run(cancellationToken);
        }
    }

    private static async Task<(QueueDatabase Database, Behaviour Behaviour, JobProcessor Processor)> CreateAsync(
        string provider,
        Dictionary<string, string?>? settings = null)
    {
        var behaviour = new Behaviour();
        var database = await QueueDatabase.CreateAsync(
            provider,
            services =>
            {
                services.AddSingleton(behaviour);
                services.AddJob<Probe, ProbeHandler>("probe");
            },
            settings);
        await database.UseAsync((_, queue) => queue.DispatchAsync(new Probe(1)));
        return (database, behaviour, database.Services.GetRequiredService<JobProcessor>());
    }

    private static async Task<List<QueuedJob>> RowsAsync(QueueDatabase database)
    {
        List<QueuedJob> rows = [];
        await database.UseAsync(async (context, _) => rows = await context.Set<QueuedJob>().AsNoTracking().ToListAsync());
        return rows;
    }

    private static async Task WaitForCancel(CancellationToken cancellationToken) =>
        await Task.Delay(Timeout.Infinite, cancellationToken);

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task A_job_that_succeeds_is_removed(string provider)
    {
        var (database, behaviour, processor) = await CreateAsync(provider);
        await using var _ = database;

        Assert.True(await processor.ProcessNextAsync(CancellationToken.None));
        Assert.False(await processor.ProcessNextAsync(CancellationToken.None));

        Assert.Equal(1, behaviour.Runs);
        Assert.Empty(await RowsAsync(database));
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task A_failing_job_waits_longer_each_time_and_is_then_kept(string provider)
    {
        var (database, behaviour, processor) = await CreateAsync(provider);
        await using var _ = database;
        behaviour.Run = _ => throw new InvalidOperationException("mail server\0 is away");

        foreach (var wait in new[] { 10, 20 })
        {
            Assert.True(await processor.ProcessNextAsync(CancellationToken.None));
            database.Clock.Advance(TimeSpan.FromSeconds(wait) - TimeSpan.FromMilliseconds(1));
            Assert.False(await processor.ProcessNextAsync(CancellationToken.None));
            database.Clock.Advance(TimeSpan.FromMilliseconds(1));
        }

        Assert.True(await processor.ProcessNextAsync(CancellationToken.None));
        database.Clock.Advance(TimeSpan.FromDays(1));
        Assert.False(await processor.ProcessNextAsync(CancellationToken.None));

        Assert.Equal(3, behaviour.Runs);
        var row = Assert.Single(await RowsAsync(database));
        Assert.NotNull(row.FailedAt);
        Assert.Null(row.LeaseId);
        Assert.Equal(3, row.Attempts);
        Assert.Equal(typeof(InvalidOperationException).FullName, row.ErrorType);
        Assert.Equal("mail server is away", row.ErrorMessage);
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task A_long_error_message_is_shortened(string provider)
    {
        var (database, behaviour, processor) = await CreateAsync(
            provider, new() { ["Queue:MaxAttempts"] = "1" });
        await using var _ = database;
        var message = new string('a', 1999) + "\U0001F600" + "tail";
        behaviour.Run = _ => throw new InvalidOperationException(message);

        await processor.ProcessNextAsync(CancellationToken.None);

        Assert.Equal(new string('a', 1999), Assert.Single(await RowsAsync(database)).ErrorMessage);
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task A_job_that_runs_too_long_is_cancelled_and_retried(string provider)
    {
        var (database, behaviour, processor) = await CreateAsync(provider);
        await using var _ = database;
        behaviour.Run = WaitForCancel;

        var processing = processor.ProcessNextAsync(CancellationToken.None);
        await behaviour.Started.Task.WaitAsync(Patience);
        database.Clock.Advance(TimeSpan.FromSeconds(60));

        Assert.True(await processing.WaitAsync(Patience));
        var row = Assert.Single(await RowsAsync(database));
        Assert.Null(row.FailedAt);
        Assert.Null(row.LeaseId);
        Assert.Equal(1, row.Attempts);
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task A_stopping_application_gives_the_job_back(string provider)
    {
        var (database, behaviour, processor) = await CreateAsync(provider);
        await using var _ = database;
        behaviour.Run = WaitForCancel;
        using var stopping = new CancellationTokenSource();

        var processing = processor.ProcessNextAsync(stopping.Token);
        await behaviour.Started.Task.WaitAsync(Patience);
        await stopping.CancelAsync();
        await processing.WaitAsync(Patience);

        var row = Assert.Single(await RowsAsync(database));
        Assert.Null(row.LeaseId);
        Assert.Equal(0, row.Attempts);
        Assert.NotNull(await database.Store.ClaimAsync(TimeSpan.FromMinutes(1), CancellationToken.None));
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task A_job_left_by_a_crashed_process_runs_again(string provider)
    {
        var (database, behaviour, processor) = await CreateAsync(provider);
        await using var _ = database;
        await database.Store.ClaimAsync(TimeSpan.FromSeconds(90), CancellationToken.None);

        Assert.False(await processor.ProcessNextAsync(CancellationToken.None));
        database.Clock.Advance(TimeSpan.FromSeconds(90));
        Assert.True(await processor.ProcessNextAsync(CancellationToken.None));

        Assert.Equal(1, behaviour.Runs);
        Assert.Empty(await RowsAsync(database));
    }

    [Fact]
    public async Task A_job_that_keeps_crashing_the_process_is_given_up()
    {
        var (database, behaviour, processor) = await CreateAsync("sqlite");
        await using var _ = database;
        for (var crash = 0; crash < 3; crash++)
        {
            await database.Store.ClaimAsync(TimeSpan.FromSeconds(90), CancellationToken.None);
            database.Clock.Advance(TimeSpan.FromSeconds(90));
        }

        await processor.ProcessNextAsync(CancellationToken.None);

        Assert.Equal(0, behaviour.Runs);
        Assert.Equal("AbandonedJob", Assert.Single(await RowsAsync(database)).ErrorType);
    }

    [Fact]
    public async Task A_job_that_cannot_be_read_fails_at_once()
    {
        var (database, behaviour, processor) = await CreateAsync("sqlite");
        await using var _ = database;
        await database.UseAsync((context, _) =>
            context.Set<QueuedJob>().ExecuteUpdateAsync(set => set.SetProperty(row => row.Name, "gone")));

        await processor.ProcessNextAsync(CancellationToken.None);

        Assert.Equal(0, behaviour.Runs);
        var row = Assert.Single(await RowsAsync(database));
        Assert.NotNull(row.FailedAt);
        Assert.Equal(typeof(JobPayloadException).FullName, row.ErrorType);
    }

    [Fact]
    public async Task The_hosted_worker_runs_waiting_jobs_and_stops()
    {
        var (database, behaviour, _) = await CreateAsync("sqlite");
        await using var disposal = database;
        var worker = Assert.Single(database.Services.GetServices<IHostedService>().OfType<QueueWorker>());

        await worker.StartAsync(CancellationToken.None);
        await behaviour.Started.Task.WaitAsync(Patience);
        await worker.StopAsync(CancellationToken.None).WaitAsync(Patience);

        Assert.Empty(await RowsAsync(database));
    }

    [Theory]
    [InlineData("Queue:Worker:Enabled", "false")]
    [InlineData("LaraSharp:RouteListFile", "routes.json")]
    public async Task The_worker_runs_nothing_when_switched_off_or_listing_routes(string setting, string value)
    {
        var (database, behaviour, _) = await CreateAsync("sqlite", new() { [setting] = value });
        await using var disposal = database;
        var worker = Assert.Single(database.Services.GetServices<IHostedService>().OfType<QueueWorker>());

        await worker.StartAsync(CancellationToken.None);
        await worker.ExecuteTask!.WaitAsync(Patience);

        Assert.Equal(0, behaviour.Runs);
        Assert.Single(await RowsAsync(database));
    }

    [Theory]
    [InlineData("Queue:MaxAttempts", "0")]
    [InlineData("Queue:TimeoutSeconds", "0")]
    [InlineData("Queue:LeaseSeconds", "60")]
    [InlineData("Queue:PollSeconds", "0")]
    [InlineData("Queue:RetryDelaySeconds", "-1")]
    public async Task Bad_settings_are_refused(string setting, string value)
    {
        await using var database = await QueueDatabase.CreateAsync("sqlite", settings: new() { [setting] = value });

        Assert.Throws<OptionsValidationException>(
            () => database.Services.GetRequiredService<IOptions<QueueOptions>>().Value);
    }
}
