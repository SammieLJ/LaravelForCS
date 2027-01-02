using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LaraSharp.Queue.Prototypes;

/// <summary>Registers the queue and its jobs.</summary>
public static partial class QueueExtensions
{
    /// <summary>Adds the queue's services and checks its settings at start-up.</summary>
    public static IServiceCollection AddLaraSharpQueue(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (services.Any(descriptor => descriptor.ServiceType == typeof(JobSerializer)))
        {
            return services;
        }

        services.AddOptions<QueueOptions>()
            .Validate(options => options.MaxPayloadBytes > 0, "Queue: MaxPayloadBytes must be greater than zero.")
            .Validate(options => options.MaxAttempts >= 1, "Queue: MaxAttempts must be at least 1.")
            .Validate(options => options.RetryDelaySeconds is >= 0 and <= 3600, "Queue: RetryDelaySeconds is 0 to 3600.")
            .Validate(options => options.TimeoutSeconds is >= 1 and <= 86400, "Queue: TimeoutSeconds is 1 to 86400.")
            .Validate(
                options => options.LeaseSeconds > options.TimeoutSeconds && options.LeaseSeconds <= 172800,
                "Queue: LeaseSeconds must be longer than TimeoutSeconds, and at most 172800.")
            .Validate(options => options.PollSeconds is >= 1 and <= 3600, "Queue: PollSeconds is 1 to 3600.")
            .ValidateOnStart();
        services.TryAddSingleton<JobSerializer>();
        services.TryAddSingleton<JobRunner>();
        return services;
    }

    /// <summary>
    /// Adds <see cref="IJobQueue"/> with jobs kept in the database of <typeparamref name="TContext"/>, and reads the
    /// <c>Queue</c> section. Unless <c>Queue:Worker:Enabled</c> is false, the application also runs the jobs.
    /// The context's model must include <c>modelBuilder.AddLaraSharpQueue()</c>.
    /// </summary>
    /// <exception cref="InvalidOperationException">The queue already uses another context.</exception>
    public static IServiceCollection AddLaraSharpQueue<TContext>(
        this IServiceCollection services,
        IConfiguration configuration)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var existing = services.FirstOrDefault(descriptor => descriptor.ServiceType == typeof(IJobStore));
        if (existing is not null)
        {
            return existing.ImplementationType == typeof(JobStore<TContext>)
                ? services
                : throw new InvalidOperationException("The queue can use only one DbContext.");
        }

        services.AddLaraSharpQueue();
        services.AddOptions<QueueOptions>().Bind(configuration.GetSection("Queue"));
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IJobStore, JobStore<TContext>>();
        services.AddScoped<IJobQueue, JobQueue<TContext>>();
        services.AddLogging();
        services.TryAddSingleton<JobProcessor>();
        services.AddHostedService<QueueWorker>();

        // larasharp queue:failed and queue:retry.
        services.TryAddSingleton(QueueCommandRequest.FromEnvironment());
        services.AddHostedService<QueueCommandService<TContext>>();
        services.TryAddEnumerable(ServiceDescriptor.Transient<IStartupFilter, QueueCommandStartupFilter>());
        return services;
    }

    /// <summary>
    /// Registers a job and its handler. <paramref name="name"/> is what is saved with each job, so keep it the same
    /// when the classes are renamed: jobs that are still waiting are found by it.
    /// </summary>
    /// <param name="services">The application's service collection.</param>
    /// <param name="name">Up to 100 lowercase letters, digits, '.', '_', ':' or '-', starting with a letter or digit.</param>
    /// <exception cref="ArgumentException">The name is not allowed.</exception>
    /// <exception cref="InvalidOperationException">The name or the job type is already registered differently.</exception>
    public static IServiceCollection AddJob<TJob, THandler>(this IServiceCollection services, string name)
        where TJob : class
        where THandler : class, IJobHandler<TJob>
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(name);
        if (!AllowedName().IsMatch(name))
        {
            throw new ArgumentException(
                "A job name has up to 100 lowercase letters, digits, '.', '_', ':' or '-', " +
                "and starts with a letter or digit.",
                nameof(name));
        }

        if (typeof(TJob).IsAbstract)
        {
            throw new InvalidOperationException($"The job {typeof(TJob).Name} must be a class that can be created.");
        }

        foreach (var descriptor in services)
        {
            if (descriptor.IsKeyedService || descriptor.ImplementationInstance is not JobRegistration existing)
            {
                continue;
            }

            var sameName = existing.Name == name;
            var sameJob = existing.JobType == typeof(TJob);
            if (sameName && sameJob && existing.HandlerType == typeof(THandler))
            {
                return services;
            }

            if (sameName || sameJob)
            {
                throw new InvalidOperationException(
                    $"Job '{existing.Name}' ({existing.JobType.Name}) is already registered; " +
                    "a name and a job type can each be used once.");
            }
        }

        services.AddLaraSharpQueue();
        services.AddSingleton<JobRegistration>(new JobRegistration<TJob, THandler>(name));
        services.TryAddScoped<THandler>();
        return services;
    }

    [GeneratedRegex(@"^[a-z0-9][a-z0-9._:-]{0,99}\z")]
    private static partial Regex AllowedName();
}
