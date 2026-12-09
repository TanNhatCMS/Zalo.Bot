namespace Zalo.Bot.Requests;

/// <summary>Use this method to send photos to a 1-1 or group chat.
/// Supports JPEG, PNG, and WebP via public HTTPS URL (max 2MB) or file id, or direct <c>multipart/form-data</c> upload (max 10MB).
/// Invalid images return error code <c>424</c>.
/// <para>Returns: The sent <see cref="Message"/> is returned.</para></summary>
public class SendPhotoRequest() : FileRequestBase<Message>("sendPhoto")
{
    /// <summary>Unique identifier for the target chat (user or group)</summary>
    [JsonPropertyName("chat_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required ChatId ChatId { get; set; }

    /// <summary>Photo to send: a public HTTPS URL (max 2MB), an id of a photo already uploaded to the platform, or an <see cref="InputFileStream"/> to upload (max 10MB).</summary>
    [JsonPropertyName("photo")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required InputFile Photo { get; set; }

    /// <summary>Optional caption (1–2000 characters) sent along with the photo.</summary>
    [JsonPropertyName("caption")]
    public string? Caption { get; set; }

    /// <inheritdoc/>
    public override HttpContent? ToHttpContent()
        => CreateFileHttpContent(ChatId, "photo", Photo, ("caption", Caption));

    /// <inheritdoc/>
    internal override string? ToAuditRequestJson()
        => ToAuditRequestJson(Photo);
}
