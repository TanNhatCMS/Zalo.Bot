using Xunit.Abstractions;
using Xunit.Sdk;
using Zalo.Bot.Args;
using Zalo.Bot.Requests.Abstractions;

namespace Zalo.Bot.Tests.Integ.Framework;

internal sealed class RetryZaloBotClient : IZaloBotClient
{
    private readonly ZaloBotClient _inner;
    private readonly IMessageSink _diagnosticMessageSink;
    private readonly int _retryMax;
    private readonly TimeSpan _defaultTimeout;
    private Stream[]? _testStreams;

    public RetryZaloBotClient(
        TestConfiguration configuration,
        IMessageSink diagnosticMessageSink,
        CancellationToken ct = default)
    {
        ZaloBotClientOptions options = new(configuration.ApiToken)
        {
            RetryMaxAttempts = Math.Max(1, configuration.RetryCount),
            RetryBaseBackoffSeconds = 2,
            RetryBackoffMultiplier = 2.0,
        };
        _inner = new ZaloBotClient(options, cancellationToken: ct);
        _diagnosticMessageSink = diagnosticMessageSink;
        _retryMax = Math.Max(1, configuration.RetryCount);
        _defaultTimeout = TimeSpan.FromSeconds(Math.Max(1, configuration.DefaultRetryTimeout));
    }

    public bool LocalBotServer => _inner.LocalBotServer;
    public long? BotId => _inner.BotId;
    public TimeSpan Timeout { get => _inner.Timeout; set => _inner.Timeout = value; }
    public CancellationToken GlobalCancelToken => _inner.GlobalCancelToken;
    public IExceptionParser ExceptionsParser { get => _inner.ExceptionsParser; set => _inner.ExceptionsParser = value; }

    public event AsyncEventHandler<ApiRequestEventArgs>? OnMakingApiRequest
    {
        add => _inner.OnMakingApiRequest += value;
        remove => _inner.OnMakingApiRequest -= value;
    }

    public event AsyncEventHandler<ApiResponseEventArgs>? OnApiResponseReceived
    {
        add => _inner.OnApiResponseReceived += value;
        remove => _inner.OnApiResponseReceived -= value;
    }

    public void WithStreams(Stream[] streams) => _testStreams = streams;

    public async Task<TResponse> SendRequest<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ApiRequestException lastException = new("Should never be thrown", ZaloErrorCode.QuotaExceeded);

        try
        {
            for (int i = 0; i < _retryMax; i++)
            {
                try
                {
                    return await _inner.SendRequest(request, cancellationToken);
                }
                catch (ApiRequestException e) when (e.ErrorCode == ZaloErrorCode.QuotaExceeded)
                {
                    lastException = e;
                    string message = $"Retry attempt {i + 1}. Waiting {_defaultTimeout} before retrying.";
                    _diagnosticMessageSink.OnMessage(new Xunit.Sdk.DiagnosticMessage(message));
                    await Task.Delay(_defaultTimeout, cancellationToken);
                    if (_testStreams is not null)
                    {
                        foreach (Stream stream in _testStreams)
                        {
                            if (stream.CanSeek)
                            {
                                stream.Position = 0;
                            }
                        }
                    }
                }
            }
        }
        finally
        {
            _testStreams = null;
        }

        throw lastException;
    }

    public Task<bool> TestApi(CancellationToken cancellationToken = default)
        => _inner.TestApi(cancellationToken);
}

internal static class RetryZaloBotClientExtensions
{
    public static IZaloBotClient WithStreams(this IZaloBotClient botClient, params Stream[] streams)
    {
        if (botClient is RetryZaloBotClient retry)
        {
            retry.WithStreams(streams);
        }

        return botClient;
    }
}
