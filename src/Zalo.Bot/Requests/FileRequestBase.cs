namespace Zalo.Bot.Requests;

/// <summary>Represents an API request that sends a file via URL/file id or <c>multipart/form-data</c> upload.</summary>
/// <typeparam name="TResponse">Type of result expected in result</typeparam>
/// <param name="methodName">Zalo Bot API method</param>
public abstract class FileRequestBase<TResponse>(string methodName) : RequestBase<TResponse>(methodName)
{
    /// <summary>Builds either a <c>multipart/form-data</c> payload (when <paramref name="file"/> is an <see cref="InputFileStream"/>)
    /// or a JSON body (when <paramref name="file"/> is a URL or file id).</summary>
    /// <param name="chatId">Target chat identifier</param>
    /// <param name="multipartFieldName">Multipart form field name for the uploaded file</param>
    /// <param name="file">The file to send</param>
    /// <param name="extraFields">Optional extra string fields included when sending multipart form data</param>
    /// <returns>The HTTP content for the request</returns>
    protected HttpContent CreateFileHttpContent(
        ChatId chatId,
        string multipartFieldName,
        InputFile file,
        params (string Name, string? Value)[] extraFields)
    {
        ArgumentNullException.ThrowIfNull(chatId);
        ArgumentException.ThrowIfNullOrWhiteSpace(multipartFieldName);
        ArgumentNullException.ThrowIfNull(file);

        if (file is InputFileStream stream)
        {
            return CreateMultipartContent(chatId, multipartFieldName, stream, extraFields);
        }

        if (file is InputFileId id)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(id.Id, nameof(file));
        }

        return ToJsonHttpContent();
    }

    /// <summary>Returns the serialized JSON body for audit logging, or <see langword="null"/> when uploading via <see cref="InputFileStream"/>.</summary>
    /// <param name="file">The file attached to this request</param>
    /// <returns>Serialized JSON or <see langword="null"/></returns>
    protected string? ToAuditRequestJson(InputFile file)
        => file is InputFileStream ? null : base.ToAuditRequestJson();

    private static MultipartFormDataContent CreateMultipartContent(
        ChatId chatId,
        string multipartFieldName,
        InputFileStream stream,
        params (string Name, string? Value)[] extraFields)
    {
        var content = new MultipartFormDataContent();
        try
        {
            content.Add(new StringContent(chatId.ToString()), "chat_id");
            foreach (var (name, value) in extraFields)
            {
                if (value is not null)
                {
                    content.Add(new StringContent(value), name);
                }
            }

            content.Add(stream.CreateHttpContent(), multipartFieldName, stream.FileName ?? "file");
            return content;
        }
        catch
        {
            content.Dispose();
            throw;
        }
    }
}
