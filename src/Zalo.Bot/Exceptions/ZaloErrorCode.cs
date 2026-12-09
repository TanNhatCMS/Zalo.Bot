namespace Zalo.Bot.Exceptions;

/// <summary>Official Zalo Bot API error codes (per docs/error-code.md).</summary>
public static class ZaloErrorCode
{
    /// <summary>400 — Bad request (missing required parameter or invalid parameter).</summary>
    public const int BadRequest = 400;

    /// <summary>401 — Unauthorized (access token expired or invalid).</summary>
    public const int Unauthorized = 401;

    /// <summary>403 — Internal server error (platform error, please try again later).</summary>
    public const int InternalServerError = 403;

    /// <summary>404 — Not found (invalid endpoint path or API method name).</summary>
    public const int NotFound = 404;

    /// <summary>408 — Request timeout (<c>getUpdates</c> received no updates before timeout).</summary>
    public const int RequestTimeout = 408;

    /// <summary>410 — Invalid <c>chat_id</c>.</summary>
    public const int InvalidChatId = 410;

    /// <summary>422 — Bot is not allowed to send messages to this <c>chat_id</c>.</summary>
    public const int CannotMessageUser = 422;

    /// <summary>423 — Message contains sensitive or prohibited content.</summary>
    public const int ProhibitedContent = 423;

    /// <summary>424 — Invalid photo (<c>sendPhoto</c>).</summary>
    public const int InvalidPhoto = 424;

    /// <summary>425 — Invalid sticker (<c>sendSticker</c>).</summary>
    public const int InvalidSticker = 425;

    /// <summary>426 — Daily <c>testWebhook</c> call limit exceeded.</summary>
    public const int TestWebhookLimitExceeded = 426;

    /// <summary>428 — Invalid audio file (<c>sendVoice</c>).</summary>
    public const int InvalidVoice = 428;

    /// <summary>429 — Quota exceeded (monthly bot message limit reached).</summary>
    public const int QuotaExceeded = 429;

    /// <summary>431 — Invalid <c>file_url</c> (<c>sendFile</c>).</summary>
    public const int InvalidFileUrl = 431;

    /// <summary>432 — Unsupported file format (<c>sendFile</c>).</summary>
    public const int UnsupportedFileFormat = 432;

    /// <summary>433 — File exceeds maximum allowed size (<c>sendFile</c>).</summary>
    public const int FileSizeExceeded = 433;

    /// <summary>503 — Service unavailable (system maintenance, please try again later).</summary>
    public const int ServiceUnavailable = 503;
}
