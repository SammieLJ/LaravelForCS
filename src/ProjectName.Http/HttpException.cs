namespace ProjectName.Http;

/// <summary>An error that maps to a specific HTTP status code. The message is sent to the client.</summary>
public sealed class HttpException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="statusCode">A client or server error status code (400-599).</param>
    /// <param name="message">A message that is safe to show to the client.</param>
    public HttpException(int statusCode, string message)
        : base(message)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(statusCode, 400);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(statusCode, 599);
        StatusCode = statusCode;
    }

    /// <summary>The HTTP status code of the response.</summary>
    public int StatusCode { get; }
}
