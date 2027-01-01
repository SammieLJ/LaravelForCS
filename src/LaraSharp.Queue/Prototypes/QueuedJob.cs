namespace LaraSharp.Queue.Prototypes;

/// <summary>
/// One row of the queue. Times are milliseconds since 1970 in UTC, because every provider compares and sorts
/// numbers the same way.
/// </summary>
internal sealed class QueuedJob
{
    public long Id { get; set; }

    public required string Name { get; set; }

    public required string Payload { get; set; }

    public int Attempts { get; set; }

    public long CreatedAt { get; set; }

    public long AvailableAt { get; set; }

    /// <summary>Identifies the claim that currently holds the job.</summary>
    public Guid? LeaseId { get; set; }

    public long? LeasedUntil { get; set; }

    public long? FailedAt { get; set; }

    public string? ErrorType { get; set; }

    public string? ErrorMessage { get; set; }
}
