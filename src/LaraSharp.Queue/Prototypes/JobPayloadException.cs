namespace LaraSharp.Queue.Prototypes;

/// <summary>
/// A saved job cannot be turned back into work: its name is not registered, or its data cannot be read or is too
/// large. Running it again would fail the same way. The message never contains the job's data.
/// </summary>
public sealed class JobPayloadException : Exception
{
    /// <summary>Creates the exception.</summary>
    public JobPayloadException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
