using System.Text.Json;
using LaraSharp.Queue.Prototypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace LaraSharp.Queue.Tests;

public sealed class QueueCommandTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    public static TheoryData<string> Providers => QueueDatabase.Providers;

    // Two failed jobs and one that is waiting.
    private static async Task<QueueDatabase> CreateAsync(string provider, QueueCommandRequest? request = null)
    {
        var database = await QueueDatabase.CreateAsync(provider, services =>
        {
            if (request is not null)
            {
                services.AddSingleton(request);
            }
        });
        for (var number = 1; number <= 2; number++)
        {
            await database.UseAsync((_, queue) => queue.DispatchAsync(new Work(1)));
            var job = await database.Store.ClaimAsync(TimeSpan.FromMinutes(1), None);
            await database.Store.FailAsync(job!, "System.TimeoutException", $"slow {number}", None);
            database.Clock.Now += TimeSpan.FromSeconds(1);
        }

        await database.UseAsync((_, queue) => queue.DispatchAsync(new Work(3)));
        return database;
    }

    private static QueueCommandService<ShopContext> Service(QueueDatabase database) =>
        Assert.Single(database.Services.GetServices<IHostedService>().OfType<QueueCommandService<ShopContext>>());

    private static async Task<List<QueuedJob>> RowsAsync(QueueDatabase database)
    {
        List<QueuedJob> rows = [];
        await database.UseAsync(async (context, _) =>
            rows = await context.Set<QueuedJob>().AsNoTracking().OrderBy(row => row.Id).ToListAsync());
        return rows;
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task Failed_lists_only_failed_jobs_newest_first(string provider)
    {
        await using var database = await CreateAsync(provider);

        var result = await Service(database).ExecuteAsync("failed", None);

        Assert.Null(result.Error);
        Assert.Equal(2, result.Total);
        Assert.Equal(["slow 2", "slow 1"], result.Jobs.Select(job => job.ErrorMessage));
        Assert.All(result.Jobs, job => Assert.Equal(1, job.Attempts));
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public async Task Retry_makes_one_or_all_failed_jobs_available_again(string provider)
    {
        await using var database = await CreateAsync(provider);
        var service = Service(database);
        var first = (await RowsAsync(database))[0].Id;

        Assert.Equal(1, (await service.ExecuteAsync($"retry:{first}", None)).Retried);
        var row = (await RowsAsync(database))[0];
        Assert.Null(row.FailedAt);
        Assert.Null(row.ErrorMessage);
        Assert.Equal(0, row.Attempts);

        Assert.Equal(1, (await service.ExecuteAsync("retry:all", None)).Retried);
        Assert.All(await RowsAsync(database), job => Assert.Null(job.FailedAt));
        Assert.Equal(0, (await service.ExecuteAsync("retry:all", None)).Retried);
    }

    [Theory]
    [InlineData("retry:999")]
    [InlineData("retry:")]
    [InlineData("drop")]
    public async Task Unknown_ids_and_commands_are_errors(string command)
    {
        await using var database = await CreateAsync("sqlite");

        var result = await Service(database).ExecuteAsync(command, None);

        Assert.NotNull(result.Error);
        Assert.Equal(2, (await RowsAsync(database)).Count(row => row.FailedAt is not null));
    }

    [Fact]
    public async Task A_requested_command_writes_its_answer_and_keeps_the_worker_off()
    {
        var file = Path.Combine(Path.GetTempPath(), $"queue-{Guid.NewGuid():N}.json");
        try
        {
            await using var database = await CreateAsync("sqlite", new QueueCommandRequest("failed", file));
            var worker = Assert.Single(database.Services.GetServices<IHostedService>().OfType<QueueWorker>());

            await Service(database).StartingAsync(None);
            await worker.StartAsync(None);
            await worker.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(30));

            using var answer = JsonDocument.Parse(await File.ReadAllTextAsync(file));
            Assert.Equal(2, answer.RootElement.GetProperty("jobs").GetArrayLength());
            Assert.Null((await RowsAsync(database))[2].LeaseId);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public async Task Without_a_request_nothing_happens()
    {
        await using var database = await CreateAsync("sqlite", new QueueCommandRequest("retry:all", null));

        await Service(database).StartingAsync(None);

        Assert.Equal(2, (await RowsAsync(database)).Count(row => row.FailedAt is not null));
    }
}
