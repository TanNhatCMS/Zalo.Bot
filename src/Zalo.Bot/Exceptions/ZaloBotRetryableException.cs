namespace Zalo.Bot.Exceptions;

/// <summary>Represents a retryable API error (official code 408 request timeout, 429 quota exceeded, or 503 service unavailable)
/// whose retries were exhausted. Carries the code and description of the last failed attempt.</summary>
#pragma warning disable CA1032
public class ZaloBotRetryableException : ApiRequestException
#pragma warning restore CA1032
{
    /// <summary>Initializes a new instance of the <see cref="ZaloBotRetryableException"/> class.</summary>
    /// <param name="description">The description returned by the platform on the last failed attempt.</param>
    /// <param name="errorCode">The official error code (408/429/503).</param>
    public ZaloBotRetryableException(string? description, int errorCode) : base(description, errorCode) { }
}
