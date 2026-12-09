namespace Zalo.Bot.Exceptions;

/// <summary>Maps official Zalo Bot API error codes (see <see cref="ZaloErrorCode"/>) to
/// <see cref="ZaloErrorCategory"/> and builds the matching exception.</summary>
public static class ZaloSdkErrorTaxonomy
{
    /// <summary>Category for an official error code. Codes outside the official table map to <see cref="ZaloErrorCategory.Unknown"/>.</summary>
    public static ZaloErrorCategory CategoryOf(int errorCode) => errorCode switch
    {
        ZaloErrorCode.BadRequest
            or ZaloErrorCode.NotFound
            or ZaloErrorCode.InvalidChatId
            or ZaloErrorCode.CannotMessageUser
            or ZaloErrorCode.ProhibitedContent
            or ZaloErrorCode.InvalidPhoto
            or ZaloErrorCode.InvalidSticker
            or ZaloErrorCode.TestWebhookLimitExceeded
            or ZaloErrorCode.InvalidVoice
            or ZaloErrorCode.InvalidFileUrl
            or ZaloErrorCode.UnsupportedFileFormat
            or ZaloErrorCode.FileSizeExceeded => ZaloErrorCategory.NonRetryable,
        ZaloErrorCode.Unauthorized => ZaloErrorCategory.Token,
        ZaloErrorCode.InternalServerError => ZaloErrorCategory.ServerRetry,
        ZaloErrorCode.RequestTimeout
            or ZaloErrorCode.QuotaExceeded
            or ZaloErrorCode.ServiceUnavailable => ZaloErrorCategory.Retryable,
        _ => ZaloErrorCategory.Unknown,
    };

    /// <summary>Indicates whether requests failing with this code should be retried (408/429/503) with backoff.</summary>
    public static bool IsRetryable(int errorCode) => CategoryOf(errorCode) == ZaloErrorCategory.Retryable;

    /// <summary>Indicates whether requests failing with this code should be retried exactly once (403).</summary>
    public static bool IsServerRetry(int errorCode) => CategoryOf(errorCode) == ZaloErrorCategory.ServerRetry;

    /// <summary>Builds the exception matching the official error code. Messages never contain the access token.</summary>
    public static ApiRequestException CreateException(int errorCode, string? description)
        => CategoryOf(errorCode) switch
        {
            ZaloErrorCategory.Token => new ZaloBotTokenException(description, errorCode),
            ZaloErrorCategory.Retryable => new ZaloBotRetryableException(description, errorCode),
            _ => new ApiRequestException(description, errorCode),
        };
}
