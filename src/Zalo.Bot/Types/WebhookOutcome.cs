namespace Zalo.Bot.Types;

/// <summary>Machine-readable <c>outcome</c> codes returned by <c>testWebhook</c> (and <c>setWebhook</c> verification).</summary>
public static class WebhookOutcome
{
    /// <summary>Webhook URL responded with a 2xx status code.</summary>
    public const string Ok = "webhook.ok";

    /// <summary>Webhook URL rejected the request with HTTP 403 (WAF/CDN/IP allowlist/User-Agent).</summary>
    public const string Http403 = "webhook.http.403";

    /// <summary>Webhook URL returned HTTP 404 (not deployed or POST not accepted).</summary>
    public const string Http404 = "webhook.http.404";

    /// <summary>Webhook URL returned a 5xx server error.</summary>
    public const string Http5xx = "webhook.http.5xx";

    /// <summary>Webhook URL returned another non-2xx status code (such as a 3xx redirect).</summary>
    public const string HttpOther = "webhook.http.other";

    /// <summary>TLS handshake failed (incomplete/expired/internal CA certificate chain).</summary>
    public const string ErrTls = "webhook.err.tls";

    /// <summary>No response received from the webhook URL (DNS, firewall, timeout, or disallowed address).</summary>
    public const string ErrUnreachable = "webhook.err.unreachable";
}
