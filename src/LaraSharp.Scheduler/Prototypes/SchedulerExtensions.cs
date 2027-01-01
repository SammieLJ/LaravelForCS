using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LaraSharp.Scheduler.Prototypes;

/// <summary>Registers scheduled jobs.</summary>
public static class SchedulerExtensions
{
    /// <summary>
    /// Queues jobs at the times given; the queue runs them. It needs <c>AddLaraSharpQueue&lt;TContext&gt;</c>, and
    /// <c>modelBuilder.AddLaraSharpScheduler()</c> in the context. Runs that fall due while no instance is running
    /// are skipped. Set <c>Scheduler:Enabled</c> to false to queue nothing from this application.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// A task has no time, a name is used twice, or another context already holds the schedule.
    /// </exception>
    public static IServiceCollection AddSchedule<TContext>(this IServiceCollection services, Action<Schedule> configure)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        var schedule = new Schedule();
        configure(schedule);

        var names = services
            .Where(descriptor => !descriptor.IsKeyedService)
            .Select(descriptor => descriptor.ImplementationInstance)
            .OfType<ScheduledJob>()
            .Select(job => job.Name)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var job in schedule.Jobs)
        {
            if (job.Expression is null)
            {
                throw new InvalidOperationException($"The task '{job.Name}' has no time. Call Cron.");
            }

            if (!names.Add(job.Name))
            {
                throw new InvalidOperationException($"The task name '{job.Name}' is used twice.");
            }
        }

        var runner = services.FirstOrDefault(descriptor =>
            descriptor.ServiceType.IsGenericType
            && descriptor.ServiceType.GetGenericTypeDefinition() == typeof(ScheduleRunner<>));
        if (runner is not null && runner.ServiceType != typeof(ScheduleRunner<TContext>))
        {
            throw new InvalidOperationException("The schedule can use only one DbContext.");
        }

        foreach (var job in schedule.Jobs)
        {
            services.AddSingleton(job);
        }

        services.AddLogging();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ScheduleRunner<TContext>>();
        services.AddHostedService<SchedulerService<TContext>>();
        return services;
    }
}
