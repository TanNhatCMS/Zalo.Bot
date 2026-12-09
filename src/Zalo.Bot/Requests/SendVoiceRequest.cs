namespace Zalo.Bot.Requests;

/// <summary>Use this method to send voice messages (.aac, max 16MB) to a 1-1 or group chat.
/// Supports either a public HTTPS <see cref="VoiceUrl"/> or direct <c>multipart/form-data</c> upload via <see cref="Voice"/>.
/// Invalid voice files return error code <c>428</c>.
/// <para>Returns: The sent <see cref="Message"/> is returned.</para></summary>
public class SendVoiceRequest() : RequestBase<Message>("sendVoice")
{
    /// <summary>Unique identifier for the target chat (user or group)</summary>
    [JsonPropertyName("chat_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required ChatId ChatId { get; set; }

    /// <summary>Voice to send: a public HTTPS URL to an .aac file (max 16MB). Mutually exclusive with <see cref="Voice"/>.</summary>
    [JsonPropertyName("voice_url")]
    public string? VoiceUrl { get; set; }

    /// <summary>AAC voice file (.aac, max 16MB) to upload directly via <c>multipart/form-data</c> in the <c>voice</c> field. Mutually exclusive with <see cref="VoiceUrl"/>.</summary>
    [JsonIgnore]
    public InputFile? Voice { get; set; }

    /// <inheritdoc/>
    public override HttpContent? ToHttpContent()
        => CreateMediaHttpContent(
            ChatId,
            VoiceUrl,
            Voice,
            fileFieldName: "voice",
            urlPropertyName: nameof(VoiceUrl),
            filePropertyName: nameof(Voice));

    /// <inheritdoc/>
    internal override string? ToAuditRequestJson()
        => Voice is not null ? null : base.ToAuditRequestJson();
}
