using Zalo.Bot.Args;
using Zalo.Bot.Internal;
using Zalo.Bot.Polling;

#pragma warning disable CA1001 // _receivingEvents isn't used with timer or WaitHandle, so needn't be disposed

namespace Zalo.Bot;

/// <summary>A client to use the Zalo Bot API</summary>
public class ZaloBotClient : IZaloBotClient
{
    private readonly ZaloBotClientOptions _options;
    private readonly ZaloSdkHttpSender _sender;

    /// <summary>Bot access token</summary>
    public string Token => _options.Token;

    /// <inheritdoc/>
    public bool LocalBotServer => _options.LocalBotServer;

    /// <inheritdoc/>
    public long? BotId => _options.BotId;

    /// <inheritdoc/>
    public TimeSpan Timeout
    {
        get => _options.Timeout;
        set => _options.TimeoutSeconds = (int)Math.Ceiling(value.TotalSeconds);
    }

    /// <inheritdoc/>
    public CancellationToken GlobalCancelToken { get; }

    /// <inheritdoc/>
    public IExceptionParser ExceptionsParser { get; set; } = new DefaultExceptionParser();

    /// <inheritdoc/>
    public event AsyncEventHandler<ApiRequestEventArgs>? OnMakingApiRequest;

    /// <inheritdoc/>
    public event AsyncEventHandler<ApiResponseEventArgs>? OnApiResponseReceived;

#pragma warning disable CS1591
    public delegate Task OnUpdateHandler(Update update);
    public delegate Task OnErrorHandler(Exception exception, HandleErrorSource source);
    private OnUpdateHandler? _onUpdate;
    private readonly object _receivingEventsLock = new();
    private CancellationTokenSource? _receivingEvents;

    /// <summary>Handler to be called when there is an incoming update — subscribing automatically starts
    /// the polling loop (<see cref="StartEventReceiving"/>), and removing the last subscriber stops it.</summary>
    public event OnUpdateHandler? OnUpdate { add { _onUpdate += value; StartEventReceiving(); } remove { _onUpdate -= value; StopEventReceiving(); } }

    /// <summary>Handler to be called when there was a polling error or an exception in your handlers</summary>
    public event OnErrorHandler? OnError;
#pragma warning restore CS1591

    /// <summary>Create a new <see cref="ZaloBotClient"/> instance.</summary>
    /// <param name="options">Configuration for <see cref="ZaloBotClient"/></param>
    /// <param name="httpClient">A custom <see cref="HttpClient"/>; when omitted, a client with a 3-minute connection lifetime is created</param>
    /// <param name="cancellationToken">Global cancellation token linked into every request</param>
    /// <param name="timeProvider">Time provider used for retry backoff delays; defaults to <see cref="TimeProvider.System"/></param>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="options"/> is <see langword="null"/></exception>
#pragma warning disable CA1068 // TimeProvider? trails CancellationToken to keep Telegram.Bot's 3-arg signature compatible
    public ZaloBotClient(
        ZaloBotClientOptions options,
        HttpClient? httpClient = default,
        CancellationToken cancellationToken = default,
        TimeProvider? timeProvider = default)
    {
        _options = options.ThrowIfNull();
        GlobalCancelToken = cancellationToken;
        _sender = new ZaloSdkHttpSender(
            httpClient ?? new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(3) }),
            _options,
            () => ExceptionsParser,
            timeProvider,
            RaiseOnMakingApiRequest,
            RaiseOnApiResponseReceived,
            GlobalCancelToken);
    }

    /// <summary>Create a new <see cref="ZaloBotClient"/> instance.</summary>
    /// <param name="accessToken">The bot access token</param>
    /// <param name="options">Optional configuration template (base URL, timeout, retry policy); the access token always comes from <paramref name="accessToken"/></param>
    /// <param name="httpClient">A custom <see cref="HttpClient"/></param>
    /// <param name="cancellationToken">Global cancellation token linked into every request</param>
    /// <param name="timeProvider">Time provider used for retry backoff delays</param>
    /// <exception cref="ArgumentException">Thrown if <paramref name="accessToken"/> is empty</exception>
    public ZaloBotClient(
        string accessToken,
        ZaloBotClientOptions? options = default,
        HttpClient? httpClient = default,
        CancellationToken cancellationToken = default,
        TimeProvider? timeProvider = default)
        : this(CreateOptions(accessToken, options), httpClient, cancellationToken, timeProvider)
    { }
#pragma warning restore CA1068

    /// <inheritdoc/>
    public Task<TResponse> SendRequest<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        => _sender.SendAsync(request, cancellationToken);

    /// <inheritdoc/>
    public async Task<bool> TestApi(CancellationToken cancellationToken = default)
    {
        try
        {
            await this.GetMe(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (ApiRequestException ex) when (ex.ErrorCode == ZaloErrorCode.Unauthorized)
        {
            return false;
        }
    }

    /// <summary>Parses a webhook payload (JSON body of the webhook request) into an <see cref="Update"/>.
    /// Defensive: unknown/missing fields and unexpected shapes map to <see cref="ContentType.Unknown"/>
    /// (or an update with default values) instead of throwing.</summary>
    public static Update ParseWebhookUpdate(JsonElement element) => ZaloSdkPayloadMapper.ParseUpdate(element);

    private void StartEventReceiving()
    {
        lock (_receivingEventsLock)
        {
            if (_receivingEvents is not null)
            {
                return;
            }

            _receivingEvents = CancellationTokenSource.CreateLinkedTokenSource(GlobalCancelToken);
        }

        // Default long-poll is 25s in ReceiverOptions while client Timeout is 30s.
        this.StartReceiving(
            async (_, update, _) =>
            {
                var task = _onUpdate?.Invoke(update);
                if (task is not null)
                {
                    await task.ConfigureAwait(true);
                }
            },
            async (_, ex, source, _) =>
            {
                var task = OnError?.Invoke(ex, source);
                if (task is not null)
                {
                    await task.ConfigureAwait(true);
                }
                else
                {
                    System.Diagnostics.Trace.WriteLine(ex); // fallback if OnError is unset
                }
            },
            new ReceiverOptions(),
            _receivingEvents.Token);
    }

    private void StopEventReceiving()
    {
        lock (_receivingEventsLock)
        {
            if (_onUpdate is not null || _receivingEvents is null)
            {
                return;
            }

            _receivingEvents.Cancel();
            _receivingEvents.Dispose();
            _receivingEvents = null;
        }
    }

    private async ValueTask RaiseOnMakingApiRequest(ApiRequestEventArgs args, CancellationToken cancellationToken)
    {
        if (OnMakingApiRequest is null)
        {
            return;
        }

        foreach (AsyncEventHandler<ApiRequestEventArgs> handler in OnMakingApiRequest.GetInvocationList())
        {
            await handler(this, args, cancellationToken).ConfigureAwait(false);
        }
    }

    private async ValueTask RaiseOnApiResponseReceived(ApiResponseEventArgs args, CancellationToken cancellationToken)
    {
        if (OnApiResponseReceived is null)
        {
            return;
        }

        foreach (AsyncEventHandler<ApiResponseEventArgs> handler in OnApiResponseReceived.GetInvocationList())
        {
            await handler(this, args, cancellationToken).ConfigureAwait(false);
        }
    }

    private static ZaloBotClientOptions CreateOptions(string accessToken, ZaloBotClientOptions? template)
    {
        if (template is null)
        {
            return new ZaloBotClientOptions(accessToken);
        }

        return new ZaloBotClientOptions(accessToken, template.BaseUrl == ZaloBotClientOptions.DefaultBaseUrl ? null : template.BaseUrl)
        {
            TimeoutSeconds = template.TimeoutSeconds,
            RetryMaxAttempts = template.RetryMaxAttempts,
            RetryBaseBackoffSeconds = template.RetryBaseBackoffSeconds,
            RetryBackoffMultiplier = template.RetryBackoffMultiplier,
        };
    }
}
