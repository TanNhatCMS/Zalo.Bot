namespace Zalo.Bot.Requests;

/// <summary>Use this method to send files (documents, archives, images, audio/video) to a 1-1 or group chat.
/// Supports either a public HTTPS <see cref="FileUrl"/> (max 20MB) or direct <c>multipart/form-data</c> upload via <see cref="File"/> (max 50MB).
/// Invalid files return error codes <c>431</c> (invalid URL), <c>432</c> (unsupported format), or <c>433</c> (size limit exceeded).
/// <para>Returns: The sent <see cref="Message"/> is returned.</para></summary>
public class SendFileRequest() : RequestBase<Message>("sendFile")
{
    /// <summary>Unique identifier for the target chat (user or group)</summary>
    [JsonPropertyName("chat_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required ChatId ChatId { get; set; }

    /// <summary>Public HTTPS URL pointing directly to the file (max 20MB). Mutually exclusive with <see cref="File"/>.</summary>
    [JsonPropertyName("file_url")]
    public string? FileUrl { get; set; }

    /// <summary>File content to upload directly via <c>multipart/form-data</c> in the <c>file</c> field (max 50MB). Mutually exclusive with <see cref="FileUrl"/>.</summary>
    [JsonIgnore]
    public InputFile? File { get; set; }

    /// <summary>Optional display name of the file in chat (up to 255 characters). Defaults to the name from <see cref="FileUrl"/> or <see cref="File"/>.</summary>
    [JsonPropertyName("file_name")]
    public string? FileName { get; set; }

    /// <summary>Optional caption accompanying the file (up to 2000 characters).</summary>
    [JsonPropertyName("caption")]
    public string? Caption { get; set; }

    /// <inheritdoc/>
    public override HttpContent? ToHttpContent()
        => CreateMediaHttpContent(
            ChatId,
            FileUrl,
            File,
            fileFieldName: "file",
            urlPropertyName: nameof(FileUrl),
            filePropertyName: nameof(File),
            ("file_name", FileName),
            ("caption", Caption));

    /// <inheritdoc/>
    internal override string? ToAuditRequestJson()
        => File is not null ? null : base.ToAuditRequestJson();
}
