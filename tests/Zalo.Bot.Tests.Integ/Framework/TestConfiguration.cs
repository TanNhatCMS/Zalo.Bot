using System.ComponentModel.DataAnnotations;

namespace Zalo.Bot.Tests.Integ.Framework;

public sealed class TestConfiguration : IValidatableObject
{
    public string ApiToken { get; set; } = string.Empty;

    public string? TestChatId { get; set; }

    public string? GroupChatId { get; set; }

    public string[] AllowedUserIds { get; set; } = [];

    public string? WebhookUrl { get; set; }

    public string? WebhookSecretToken { get; set; }

    public string? StickerId { get; set; }

    public string? SamplePhotoUrl { get; set; }

    public string? SampleVoiceUrl { get; set; }

    public string? SampleFileUrl { get; set; }

    public int RetryCount { get; set; } = 3;

    public int DefaultRetryTimeout { get; set; } = 30;

    public bool HasApiToken => !string.IsNullOrWhiteSpace(ApiToken);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (RetryCount < 0)
        {
            yield return new("RetryCount must be greater or equal to 0.", [nameof(RetryCount)]);
        }

        if (DefaultRetryTimeout < 0)
        {
            yield return new("DefaultRetryTimeout must be greater or equal to 0.", [nameof(DefaultRetryTimeout)]);
        }
    }
}
