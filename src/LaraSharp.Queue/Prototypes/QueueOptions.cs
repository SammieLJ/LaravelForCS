namespace LaraSharp.Queue.Prototypes;

/// <summary>Settings of the queue, read from the <c>Queue</c> section. Invalid values stop the application.</summary>
public sealed class QueueOptions
{
    /// <summary>The largest job data accepted, in bytes of UTF-8 JSON. The default is 64 KiB.</summary>
    public int MaxPayloadBytes { get; set; } = 64 * 1024;

    /// <summary>The worker that runs jobs inside this application.</summary>
    public QueueWorkerOptions Worker { get; } = new();

    /// <summary>How often a job is tried before it is kept as failed. The default is 3.</summary>
    public int MaxAttempts { get; set; } = 3;

    /// <summary>
    /// The wait before the second attempt, doubled before each later one, at most an hour. The default is 10.
    /// </summary>
    public int RetryDelaySeconds { get; set; } = 10;

    /// <summary>
    /// How long a handler may run before its cancellation token is cancelled. Handlers must pass the token on:
    /// one that ignores it keeps running. The default is 60.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 60;

    /// <summary>
    /// How long a claimed job is reserved. After it, the job of a crashed worker is taken again. It must be longer
    /// than <see cref="TimeoutSeconds"/>. The default is 90.
    /// </summary>
    public int LeaseSeconds { get; set; } = 90;

    /// <summary>How long the worker waits when there is nothing to do. The default is 1.</summary>
    public int PollSeconds { get; set; } = 1;
}

/// <summary>Settings below <c>Queue:Worker</c>.</summary>
public sealed class QueueWorkerOptions
{
    /// <summary>Whether this application runs jobs. The default is true; adding jobs works either way.</summary>
    public bool Enabled { get; set; } = true;
}
