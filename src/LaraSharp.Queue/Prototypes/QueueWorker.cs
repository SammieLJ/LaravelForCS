using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LaraSharp.Queue.Prototypes;

/// <summary>Runs jobs one after another for as long as the application runs.</summary>
internal sealed class QueueWorker(
    JobProcessor processor,
    IOptions<QueueOptions> options,
    IConfiguration? configuration,
    QueueCommandRequest command,
    TimeProvider time,
    ILogger<QueueWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // The larasharp tool starts the application to read routes or failed jobs; it must not run jobs meanwhile.
        if (!options.Value.Worker.Enabled
            || command.IsRequested
            || !string.IsNullOrEmpty(configuration?["LaraSharp:RouteListFile"]))
        {
            return;
        }

        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (await processor.ProcessNextAsync(stoppingToken))
                {
                    continue;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
#pragma warning disable CA1031 // The worker survives a database that is away; the next round tries again.
            catch (Exception exception)
#pragma warning restore CA1031
            {
                logger.LogError(exception, "The queue worker could not process a job.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(options.Value.PollSeconds), time, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
