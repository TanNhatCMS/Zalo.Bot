namespace Zalo.Bot.Requests;

/// <summary>Use this method to send voice messages (.aac, max 16MB) to a 1-1 or group chat.
/// Supports either a public HTTPS URL or direct <c>multipart/form-data</c> upload via <see cref="InputFileStream"/>.
/// Invalid voice files return error code <c>428</c>.
/// <para>Returns: The sent <see cref="Message"/> is returned.</para></summary>
public class SendVoiceRequest() : FileRequestBase<Message>("sendVoice")
{
    /// <summary>Unique identifier for the target chat (user or group)</summary>
    [JsonPropertyName("chat_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required ChatId ChatId { get; set; }

    /// <summary>Voice to send: a public HTTPS URL to an .aac file (max 16MB) or an <see cref="InputFileStream"/> to upload.</summary>
    [JsonPropertyName("voice_url")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required InputFile Voice { get; set; }

    /// <inheritdoc/>
    public override HttpContent? ToHttpContent()
        => CreateFileHttpContent(ChatId, "voice", Voice);

    /// <inheritdoc/>
    internal override string? ToAuditRequestJson()
        => ToAuditRequestJson(Voice);
}
