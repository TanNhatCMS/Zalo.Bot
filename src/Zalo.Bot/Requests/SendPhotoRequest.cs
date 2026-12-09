namespace Zalo.Bot.Requests;

/// <summary>Use this method to send photos to a 1-1 or group chat.
/// Supports JPEG, PNG, and WebP via public HTTPS URL (max 2MB) in <see cref="Photo"/> or direct <c>multipart/form-data</c> upload via <see cref="PhotoFile"/> (max 10MB).
/// Invalid images return error code <c>424</c>.
/// <para>Returns: The sent <see cref="Message"/> is returned.</para></summary>
public class SendPhotoRequest() : RequestBase<Message>("sendPhoto")
{
    /// <summary>Unique identifier for the target chat (user or group)</summary>
    [JsonPropertyName("chat_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required ChatId ChatId { get; set; }

    /// <summary>Photo to send: a public HTTPS URL (max 2MB) or an id of a photo already uploaded to the platform. Mutually exclusive with <see cref="PhotoFile"/>.</summary>
    [JsonPropertyName("photo")]
    public string? Photo { get; set; }

    /// <summary>Photo file to upload directly via <c>multipart/form-data</c> in the <c>photo</c> field (max 10MB). Mutually exclusive with <see cref="Photo"/>.</summary>
    [JsonIgnore]
    public InputFile? PhotoFile { get; set; }

    /// <summary>Caption kèm ảnh (docs apis/sendPhoto): 1–2000 ký tự, tùy chọn.</summary>
    [JsonPropertyName("caption")]
    public string? Caption { get; set; }

    /// <inheritdoc/>
    public override HttpContent? ToHttpContent()
        => CreateMediaHttpContent(
            ChatId,
            Photo,
            PhotoFile,
            fileFieldName: "photo",
            urlPropertyName: nameof(Photo),
            filePropertyName: nameof(PhotoFile),
            ("caption", Caption));

    /// <inheritdoc/>
    internal override string? ToAuditRequestJson()
        => PhotoFile is not null ? null : base.ToAuditRequestJson();
}
