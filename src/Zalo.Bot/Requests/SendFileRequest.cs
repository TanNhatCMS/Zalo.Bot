namespace Zalo.Bot.Requests;

/// <summary>Use this method to send files (documents, archives, images, audio/video) to a 1-1 or group chat.
/// Supports either a public HTTPS URL (max 20MB) or direct <c>multipart/form-data</c> upload via <see cref="InputFileStream"/> (max 50MB).
/// Invalid files return error codes <c>431</c> (invalid URL), <c>432</c> (unsupported format), or <c>433</c> (size limit exceeded).
/// <para>Returns: The sent <see cref="Message"/> is returned.</para></summary>
public class SendFileRequest() : FileRequestBase<Message>("sendFile")
{
    /// <summary>Unique identifier for the target chat (user or group)</summary>
    [JsonPropertyName("chat_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required ChatId ChatId { get; set; }

    /// <summary>File to send: a public HTTPS URL pointing directly to the file (max 20MB) or an <see cref="InputFileStream"/> to upload (max 50MB).</summary>
    [JsonPropertyName("file_url")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required InputFile File { get; set; }

    /// <summary>Optional display name of the file in chat (up to 255 characters). Defaults to the name from <see cref="File"/>.</summary>
    [JsonPropertyName("file_name")]
    public string? FileName { get; set; }

    /// <summary>Optional caption accompanying the file (up to 2000 characters).</summary>
    [JsonPropertyName("caption")]
    public string? Caption { get; set; }

    /// <inheritdoc/>
    public override HttpContent? ToHttpContent()
        => CreateFileHttpContent(ChatId, "file", File, ("file_name", FileName), ("caption", Caption));

    /// <inheritdoc/>
    internal override string? ToAuditRequestJson()
        => ToAuditRequestJson(File);
}
