using System.Net.Http.Json;

namespace Zalo.Bot.Requests;

/// <summary>Allows requests to opt in or out of audit JSON serialization without constructing <see cref="HttpContent"/>.</summary>
internal interface IAuditableRequest
{
    /// <summary>Returns the JSON request body for audit logging, or <see langword="null"/> when none applies (e.g. parameterless or multipart requests).</summary>
    string? ToAuditRequestJson();
}

/// <summary>Represents an API request</summary>
/// <typeparam name="TResponse">Type of result expected in result</typeparam>
/// <param name="methodName">Zalo Bot API method</param>
public abstract class RequestBase<TResponse>(string methodName) : IRequest<TResponse>, IAuditableRequest
{
    /// <inheritdoc/>
    [JsonIgnore]
    public HttpMethod HttpMethod { get; set; } = HttpMethod.Post;

    /// <inheritdoc/>
    [JsonIgnore]
    public string MethodName { get; } = methodName;

    /// <summary>Allows this object to be used as a response in webhooks</summary>
    [JsonIgnore]
    public bool IsWebhookResponse { get; set; }

    /// <summary>Generate content of HTTP message</summary>
    /// <returns>Content of HTTP request</returns>
    public virtual HttpContent? ToHttpContent()
        => ToJsonHttpContent();

    private JsonContent ToJsonHttpContent()
        => JsonContent.Create(this, GetType(), options: JsonBotAPI.Options);

    /// <summary>Returns the serialized JSON body for message audit logging, or <see langword="null"/> when the request has no JSON body.</summary>
    internal virtual string? ToAuditRequestJson()
        => JsonSerializer.Serialize(this, GetType(), JsonBotAPI.Options);

    /// <inheritdoc/>
    string? IAuditableRequest.ToAuditRequestJson() => ToAuditRequestJson();

    /// <summary>Validates that exactly one of <paramref name="url"/> or <paramref name="file"/> is provided
    /// and builds either a <c>multipart/form-data</c> payload or a JSON body accordingly.</summary>
    protected HttpContent? CreateMediaHttpContent(
        ChatId chatId,
        string? url,
        InputFile? file,
        string fileFieldName,
        string urlPropertyName,
        string filePropertyName,
        params (string Name, string? Value)[] extraFields)
    {
        var hasUrl = !string.IsNullOrWhiteSpace(url);
        var hasFile = file is not null;
        if (hasUrl == hasFile)
        {
            throw new ArgumentException($"Provide either {urlPropertyName} or {filePropertyName}, but not both.");
        }

        return file is not null
            ? CreateMultipartContent(chatId, fileFieldName, file, extraFields)
            : ToJsonHttpContent();
    }

    /// <summary>Builds a <c>multipart/form-data</c> payload containing <c>chat_id</c>, any non-null
    /// <paramref name="extraFields"/>, and the uploaded <paramref name="file"/>.</summary>
    protected static MultipartFormDataContent CreateMultipartContent(
        ChatId chatId,
        string fileFieldName,
        InputFile file,
        params (string Name, string? Value)[] extraFields)
    {
        ArgumentNullException.ThrowIfNull(chatId);
        ArgumentNullException.ThrowIfNull(file);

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

            content.Add(file.CreateHttpContent(), fileFieldName, file.FileName);
            return content;
        }
        catch
        {
            content.Dispose();
            throw;
        }
    }
}

/// <summary>Represents a request that doesn't require any parameters</summary>
/// <param name="methodName">Name of request method</param>
public abstract class ParameterlessRequest<TResult>(string methodName) : RequestBase<TResult>(methodName)
{
    /// <inheritdoc/>
    public override HttpContent? ToHttpContent() => default;

    /// <inheritdoc/>
    internal override string? ToAuditRequestJson() => null;
}

/// <summary>Parameterless READ-ONLY request sent via HTTP GET — docs bot.zapps.me/docs/call-api
/// khuyến nghị GET cho API truy xuất dữ liệu (POST vẫn được hỗ trợ cho mọi API).
/// Lưu ý method name trên URL phân biệt hoa thường.</summary>
/// <typeparam name="TResponse">Type of result expected in result</typeparam>
/// <param name="methodName">Name of request method</param>
public abstract class ParameterlessGetRequest<TResult> : ParameterlessRequest<TResult>
{
    /// <summary>Initializes a new GET request</summary>
    /// <param name="methodName">Name of request method</param>
    protected ParameterlessGetRequest(string methodName) : base(methodName)
    {
        HttpMethod = HttpMethod.Get;
    }
}
