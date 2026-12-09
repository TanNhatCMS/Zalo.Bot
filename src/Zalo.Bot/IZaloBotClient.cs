using Zalo.Bot.Args;

namespace Zalo.Bot;

/// <summary>A client interface to use the Zalo Bot API</summary>
public interface IZaloBotClient
{
    /// <summary><see langword="true"/> when the bot is using a custom/local Bot API server</summary>
    bool LocalBotServer { get; }

    /// <summary>Unique identifier for the bot extracted from the bot token, or <see langword="null"/> when the token has no numeric prefix</summary>
    long? BotId { get; }

    /// <summary>Timeout for requests</summary>
    TimeSpan Timeout { get; set; }

    /// <summary>Global cancellation token linked into every request</summary>
    CancellationToken GlobalCancelToken { get; }

    /// <summary>Instance of <see cref="IExceptionParser"/> to parse errors from Bot API into <see cref="ApiRequestException"/></summary>
    /// <remarks>This property is not thread safe</remarks>
    IExceptionParser ExceptionsParser { get; set; }

    /// <summary>Occurs before sending a request to API</summary>
    event AsyncEventHandler<ApiRequestEventArgs>? OnMakingApiRequest;

    /// <summary>Occurs after receiving the response to an API request</summary>
    event AsyncEventHandler<ApiResponseEventArgs>? OnApiResponseReceived;

    /// <summary>Send a request to Zalo Bot API</summary>
    /// <typeparam name="TResponse">Type of expected result in the response object</typeparam>
    /// <param name="request">API request object</param>
    /// <param name="cancellationToken">A cancellation token that can be used by other objects or threads to receive notice of cancellation</param>
    /// <returns>Result of the API request</returns>
    Task<TResponse> SendRequest<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);

    /// <summary>Test the API token</summary>
    /// <param name="cancellationToken">A cancellation token that can be used by other objects or threads to receive notice of cancellation</param>
    /// <returns><see langword="true"/> if the token is valid; <see langword="false"/> if the platform rejects it with <see cref="ZaloErrorCode.Unauthorized"/></returns>
    Task<bool> TestApi(CancellationToken cancellationToken = default);
}

/// <summary>Represents an asynchronous event handler for client events</summary>
/// <typeparam name="TArgs">Type of the event arguments</typeparam>
public delegate ValueTask AsyncEventHandler<in TArgs>(IZaloBotClient botClient, TArgs args, CancellationToken cancellationToken = default);
