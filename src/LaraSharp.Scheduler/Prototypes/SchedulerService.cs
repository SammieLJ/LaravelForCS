using LaraSharp.Queue.Prototypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LaraSharp.Scheduler.Prototypes;

/// <summary>Queues due tasks for as long as the application runs.</summary>
internal sealed class SchedulerService<TContext>(
    ScheduleRunner<TContext> runner,
    IEnumerable<ScheduledJob> jobs,
    IServiceProvider services,
    TimeProvider time,
    ILogger<SchedulerService<TContext>> logger) : BackgroundService
    where TContext : DbContext
{
    private static readonly TimeSpan WaitAfterError = TimeSpan.FromSeconds(5);

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        if (!IsEnabled())
        {
            return Task.CompletedTask;
        }

        // Mistakes in the set-up stop the application now, not at three in the morning.
        if (services.GetService<IJobStore>() is not JobStore<TContext>)
        {
            throw new InvalidOperationException(
                $"The schedule needs the queue: call AddLaraSharpQueue<{typeof(TContext).Name}>.");
        }

        var serializer = services.GetRequiredService<JobSerializer>();
        foreach (var job in jobs)
        {
            serializer.Serialize(job.Data);
        }

        runner.Start();
        return base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var wait = TimeSpan.Zero;
            try
            {
                await Task.Delay(runner.UntilNext(), time, stoppingToken);
                await runner.RunDueAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
#pragma warning disable CA1031 // A database that is away must not end the schedule.
            catch (Exception exception)
#pragma warning restore CA1031
            {
                logger.LogError(exception, "A scheduled job could not be queued.");
                wait = WaitAfterError;
            }

            if (wait > TimeSpan.Zero)
            {
                try
                {
                    await Task.Delay(wait, time, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }

    private bool IsEnabled()
    {
        var configuration = services.GetService<IConfiguration>();
        // The larasharp tool starts the application to read routes or failed jobs.
        return services.GetService<QueueCommandRequest>() is not { IsRequested: true }
            && !string.Equals(configuration?["Scheduler:Enabled"], "false", StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrEmpty(configuration?["LaraSharp:RouteListFile"]);
    }
}
