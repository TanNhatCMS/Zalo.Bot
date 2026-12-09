namespace Zalo.Bot.Requests;

/// <summary>Use this method to verify webhook delivery works end to end. No parameters. Daily rate limits apply (error <c>426</c>).
/// <para>Returns: A <see cref="WebhookVerification"/> describing the verification outcome.</para></summary>
public class TestWebhookRequest() : ParameterlessRequest<WebhookVerification>("testWebhook")
{ }
