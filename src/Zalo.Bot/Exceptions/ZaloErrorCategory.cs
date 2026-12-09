namespace Zalo.Bot.Exceptions;

/// <summary>Category of a Zalo Bot API error, based on the official error codes
/// (400..503; see <see cref="ZaloErrorCode"/>) or on the failure origin (parse/network).</summary>
public enum ZaloErrorCategory
{
    /// <summary>Error without a recognizable official code</summary>
    Unknown = 0,
    /// <summary>401 — access token invalid or expired</summary>
    Token,
    /// <summary>408/429/503 — request timeout, monthly quota exceeded, or service maintenance; safe to retry with backoff</summary>
    Retryable,
    /// <summary>400/404/410/422/423/424/425/426/428/431/432/433 — client, validation, or policy error; retrying will not help</summary>
    NonRetryable,
    /// <summary>403 — Zalo internal server error; retried exactly once</summary>
    ServerRetry,
    /// <summary>Response body could not be parsed</summary>
    Parse,
    /// <summary>Network/transport failure (connection, DNS, TLS, timeout)</summary>
    Network,
}
