namespace AiSolidGuardian.Common;

/// <summary>
/// Base exception type for unrecoverable domain errors raised by AiSolidGuardian.
/// </summary>
public class GuardianException : Exception
{
    /// <summary>Initialises a new <see cref="GuardianException"/>.</summary>
    /// <param name="message">Human-readable error message.</param>
    public GuardianException(string message) : base(message) { }

    /// <summary>Initialises a new <see cref="GuardianException"/>.</summary>
    /// <param name="message">Human-readable error message.</param>
    /// <param name="inner">The underlying exception.</param>
    public GuardianException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>Thrown when the Claude API call cannot be completed.</summary>
public sealed class ClaudeApiException : GuardianException
{
    /// <summary>HTTP status code returned by the API, if any.</summary>
    public int? StatusCode { get; }

    /// <summary>Initialises a new <see cref="ClaudeApiException"/>.</summary>
    /// <param name="message">Human-readable error message.</param>
    /// <param name="statusCode">HTTP status code.</param>
    /// <param name="inner">The underlying exception.</param>
    public ClaudeApiException(string message, int? statusCode = null, Exception? inner = null)
        : base(message, inner ?? new Exception("Claude API error"))
    {
        StatusCode = statusCode;
    }
}
