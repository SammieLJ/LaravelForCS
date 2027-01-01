using Microsoft.Extensions.DependencyInjection;

namespace LaraSharp.Queue.Prototypes;

/// <summary>Runs one saved job with its handler, in a dependency injection scope of its own.</summary>
internal sealed class JobRunner(JobSerializer serializer, IServiceScopeFactory scopes)
{
    public async Task RunAsync(string name, string payload, CancellationToken cancellationToken)
    {
        var (registration, job) = serializer.Deserialize(name, payload);
        await RunAsync(registration, job, cancellationToken);
    }

    public async Task RunAsync(JobRegistration registration, object job, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        await registration.InvokeAsync(scope.ServiceProvider, job, cancellationToken);
    }
}
