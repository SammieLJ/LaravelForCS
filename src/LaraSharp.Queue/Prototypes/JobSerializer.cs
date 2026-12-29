using System.Collections.Frozen;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace LaraSharp.Queue.Prototypes;

/// <summary>
/// Turns jobs into a name and JSON, and back. Only registered types are ever created: the saved name is looked up in
/// the registrations and is never treated as a type name.
/// </summary>
internal sealed class JobSerializer
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    private readonly FrozenDictionary<string, JobRegistration> _byName;
    private readonly FrozenDictionary<Type, JobRegistration> _byType;
    private readonly IOptions<QueueOptions> _options;

    public JobSerializer(IEnumerable<JobRegistration> registrations, IOptions<QueueOptions> options)
    {
        var all = registrations.ToArray();
        _byName = all.ToFrozenDictionary(registration => registration.Name, StringComparer.Ordinal);
        _byType = all.ToFrozenDictionary(registration => registration.JobType);
        _options = options;
    }

    public (string Name, string Payload) Serialize(object job)
    {
        ArgumentNullException.ThrowIfNull(job);
        if (!_byType.TryGetValue(job.GetType(), out var registration))
        {
            throw new InvalidOperationException(
                $"The job {job.GetType().Name} is not registered. Register it with AddJob.");
        }

        var payload = JsonSerializer.Serialize(job, registration.JobType, Json);
        EnsureSize(registration.Name, payload);
        return (registration.Name, payload);
    }

    public (JobRegistration Registration, object Job) Deserialize(string name, string payload)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(payload);
        if (!_byName.TryGetValue(name, out var registration))
        {
            throw new JobPayloadException("No job is registered under the saved name.");
        }

        EnsureSize(registration.Name, payload);

        object? job;
        try
        {
            job = JsonSerializer.Deserialize(payload, registration.JobType, Json);
        }
#pragma warning disable CA1031 // Whatever a constructor or converter throws, the data cannot be read.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            throw new JobPayloadException($"The data of job '{registration.Name}' cannot be read.", exception);
        }

        return job is null
            ? throw new JobPayloadException($"The data of job '{registration.Name}' is empty.")
            : (registration, job);
    }

    private void EnsureSize(string name, string payload)
    {
        var limit = _options.Value.MaxPayloadBytes;
        if (Encoding.UTF8.GetByteCount(payload) > limit)
        {
            throw new JobPayloadException($"The data of job '{name}' is larger than {limit} bytes.");
        }
    }
}
