using Microsoft.Extensions.DependencyInjection;

namespace LaraSharp.Queue.Prototypes;

internal abstract class JobRegistration(string name, Type jobType, Type handlerType)
{
    public string Name { get; } = name;

    public Type JobType { get; } = jobType;

    public Type HandlerType { get; } = handlerType;

    public abstract Task InvokeAsync(IServiceProvider services, object job, CancellationToken cancellationToken);
}

internal sealed class JobRegistration<TJob, THandler>(string name)
    : JobRegistration(name, typeof(TJob), typeof(THandler))
    where TJob : class
    where THandler : class, IJobHandler<TJob>
{
    public override Task InvokeAsync(IServiceProvider services, object job, CancellationToken cancellationToken) =>
        services.GetRequiredService<THandler>().HandleAsync((TJob)job, cancellationToken);
}
