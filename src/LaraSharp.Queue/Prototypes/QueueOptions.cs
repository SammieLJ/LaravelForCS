namespace LaraSharp.Queue.Prototypes;

/// <summary>Settings of the queue. Change them with <c>services.Configure&lt;QueueOptions&gt;(...)</c>.</summary>
public sealed class QueueOptions
{
    /// <summary>The largest job data accepted, in bytes of UTF-8 JSON. The default is 64 KiB.</summary>
    public int MaxPayloadBytes { get; set; } = 64 * 1024;
}
