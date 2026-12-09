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

    /// <inheritdoc/>
    [JsonIgnore]
    public bool IsWebhookResponse { get; set; }

    /// <summary>Generate content of HTTP message</summary>
    /// <returns>Content of HTTP request</returns>
    public virtual HttpContent? ToHttpContent()
        => ToJsonHttpContent();

    /// <summary>Creates JSON HTTP content for this request using <see cref="JsonBotAPI.Options"/>.</summary>
    protected HttpContent ToJsonHttpContent()
        => JsonContent.Create(this, GetType(), options: JsonBotAPI.Options);

    /// <summary>Returns the serialized JSON body for message audit logging, or <see langword="null"/> when the request has no JSON body.</summary>
    internal virtual string? ToAuditRequestJson()
        => JsonSerializer.Serialize(this, GetType(), JsonBotAPI.Options);

    /// <inheritdoc/>
    string? IAuditableRequest.ToAuditRequestJson() => ToAuditRequestJson();
}

/// <summary>Represents a request that doesn't require any parameters</summary>
/// <typeparam name="TResult">Type of result expected in result</typeparam>
/// <param name="methodName">Name of request method</param>
public abstract class ParameterlessRequest<TResult>(string methodName) : RequestBase<TResult>(methodName)
{
    /// <inheritdoc/>
    public override HttpContent? ToHttpContent() => default;

    /// <inheritdoc/>
    internal override string? ToAuditRequestJson() => null;
}

/// <summary>Parameterless read-only request sent via HTTP GET (per docs/call-api).</summary>
/// <typeparam name="TResult">Type of result expected in result</typeparam>
public abstract class ParameterlessGetRequest<TResult> : ParameterlessRequest<TResult>
{
    /// <summary>Initializes a new GET request</summary>
    /// <param name="methodName">Name of request method</param>
    protected ParameterlessGetRequest(string methodName) : base(methodName)
    {
        HttpMethod = HttpMethod.Get;
    }
}
