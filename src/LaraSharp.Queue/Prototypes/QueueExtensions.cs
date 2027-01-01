using System.Text.RegularExpressions;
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
            .ValidateOnStart();
        services.TryAddSingleton<JobSerializer>();
        services.TryAddSingleton<JobRunner>();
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
