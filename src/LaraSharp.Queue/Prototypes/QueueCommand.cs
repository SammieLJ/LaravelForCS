using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace LaraSharp.Queue.Prototypes;

/// <summary>
/// What <c>larasharp queue:failed</c> or <c>queue:retry</c> asks of the application. It is read only from
/// environment variables, so neither a settings file nor a command-line argument of the application can ask it.
/// </summary>
internal sealed record QueueCommandRequest(string? Command, string? ResultFile)
{
    internal const string CommandVariable = "LaraSharp__QueueCommand";

    internal const string ResultFileVariable = "LaraSharp__QueueCommandFile";

    public bool IsRequested => !string.IsNullOrEmpty(Command) && !string.IsNullOrEmpty(ResultFile);

    public static QueueCommandRequest FromEnvironment() => new(
        Environment.GetEnvironmentVariable(CommandVariable),
        Environment.GetEnvironmentVariable(ResultFileVariable));
}

internal sealed record FailedJob(
    long Id,
    string Name,
    int Attempts,
    DateTimeOffset FailedAt,
    string? ErrorType,
    string? ErrorMessage);

internal sealed record QueueCommandResult(string? Error, int Retried, int Total, IReadOnlyList<FailedJob> Jobs);

/// <summary>
/// Does the requested operation before the application has started, writes the result and stops the application.
/// </summary>
internal sealed class QueueCommandService<TContext>(
    QueueCommandRequest request,
    IServiceProvider services,
    TimeProvider time) : IHostedLifecycleService
    where TContext : DbContext
{
    private const int MostListed = 1000;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task StartingAsync(CancellationToken cancellationToken)
    {
        if (!request.IsRequested)
        {
            return;
        }

        QueueCommandResult result;
        try
        {
            result = await ExecuteAsync(request.Command!, cancellationToken);
        }
#pragma warning disable CA1031 // The tool reports whatever went wrong.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            result = Failure($"The queue could not be read or changed: {exception.Message}");
        }

        await File.WriteAllTextAsync(
            request.ResultFile!, JsonSerializer.Serialize(result, Json), cancellationToken);

        // Stopping during start-up would cancel the start, so wait until it is over.
        var lifetime = services.GetService<IHostApplicationLifetime>();
        lifetime?.ApplicationStarted.Register(lifetime.StopApplication);
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    internal async Task<QueueCommandResult> ExecuteAsync(string command, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var jobs = JobQueue<TContext>.Jobs(scope.ServiceProvider.GetRequiredService<TContext>());
        var failed = jobs.Where(job => job.FailedAt != null);

        if (command == "failed")
        {
            var total = await failed.CountAsync(cancellationToken);
            var rows = await failed.AsNoTracking()
                .OrderByDescending(job => job.FailedAt)
                .ThenByDescending(job => job.Id)
                .Take(MostListed)
                .ToListAsync(cancellationToken);
            return new QueueCommandResult(null, 0, total,
            [
                .. rows.Select(job => new FailedJob(
                    job.Id,
                    job.Name,
                    job.Attempts,
                    DateTimeOffset.FromUnixTimeMilliseconds(job.FailedAt!.Value),
                    job.ErrorType,
                    job.ErrorMessage)),
            ]);
        }

        var which = command.StartsWith("retry:", StringComparison.Ordinal) ? command["retry:".Length..] : null;
        if (which != "all")
        {
            if (!long.TryParse(which, out var id))
            {
                return Failure("The application does not know this queue command.");
            }

            failed = failed.Where(job => job.Id == id);
        }

        var now = time.GetUtcNow().ToUnixTimeMilliseconds();
        var retried = await failed.ExecuteUpdateAsync(
            set => set
                .SetProperty(job => job.FailedAt, (long?)null)
                .SetProperty(job => job.ErrorType, (string?)null)
                .SetProperty(job => job.ErrorMessage, (string?)null)
                .SetProperty(job => job.Attempts, 0)
                .SetProperty(job => job.AvailableAt, now),
            cancellationToken);

        return retried == 0 && which != "all"
            ? Failure($"No failed job has the id {which}.")
            : new QueueCommandResult(null, retried, 0, []);
    }

    private static QueueCommandResult Failure(string message) => new(message, 0, 0, []);
}

/// <summary>While a queue command runs, every request is answered with 503 and reaches none of the application.</summary>
internal sealed class QueueCommandStartupFilter(QueueCommandRequest request) : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => request.IsRequested
        ? app => app.Run(context =>
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return Task.CompletedTask;
        })
        : next;
}
