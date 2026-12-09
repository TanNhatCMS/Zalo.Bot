using Zalo.Bot.Args;
using Zalo.Bot.Requests;
using Zalo.Bot.Requests.Abstractions;

#pragma warning disable CS0067

namespace Zalo.Bot.UnitTests.Polling;

public class MockClientOptions
{
    public bool HandleNegativeOffset { get; set; }
    public string[] Messages { get; set; } = [];
    public int RequestDelay { get; set; } = 10;
    public Exception? ExceptionToThrow { get; set; }
    public CancellationToken GlobalCancelToken { get; set; }
}

public class MockZaloBotClient : IZaloBotClient
{
    private readonly Queue<string[]> _messages;

    public long? LastOffsetRequested { get; private set; }
    public int MessageGroupsLeft => _messages.Count;
    public MockClientOptions Options { get; }

    public MockZaloBotClient(MockClientOptions? options = default)
    {
        Options = options ?? new();
        _messages = new(Options.Messages.Select(message => message.Split('-')));
    }

    public MockZaloBotClient(params string[] messages)
    {
        Options = new();
        _messages = new(messages.Select(message => message.Split('-')));
    }

    public async Task<TResponse> SendRequest<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        if (request is not GetUpdatesRequest getUpdatesRequest)
            throw new NotSupportedException() { Data = { ["request"] = request } };

        Options.GlobalCancelToken.ThrowIfCancellationRequested();
        await Task.Delay(Options.RequestDelay, cancellationToken);

        if (getUpdatesRequest.Offset.HasValue && getUpdatesRequest.Offset == LastOffsetRequested && _messages.Count != 0)
            throw new InvalidOperationException("Repeating same request.Offset is not supported");
        LastOffsetRequested = getUpdatesRequest.Offset;
        if (Options.ExceptionToThrow is not null) throw Options.ExceptionToThrow;

        if (Options.HandleNegativeOffset && getUpdatesRequest.Offset == -1)
        {
            long messageCount = _messages.Select(group => group.Length).Sum() + 1;
            string lastMessage = _messages.Last().Last();
            _messages.Clear();
            return (TResponse)(object)new Update[]
            {
                new()
                {
                    Text = lastMessage,
                    ContentType = ContentType.Text,
                    Id = messageCount,
                },
            };
        }

        if (!_messages.TryDequeue(out string[]? messages))
            return (TResponse)(object)Array.Empty<Update>();

        long baseId = getUpdatesRequest.Offset ?? 0;
        return (TResponse)(object)messages.Select((text, i) => new Update
        {
            Text = text,
            ContentType = ContentType.Text,
            Id = baseId + i + 1,
        }).ToArray();
    }

    public TimeSpan Timeout { get; set; } = TimeSpan.FromMilliseconds(50);
    public IExceptionParser ExceptionsParser { get; set; } = new DefaultExceptionParser();
    public CancellationToken GlobalCancelToken => Options.GlobalCancelToken;

    // NOT IMPLEMENTED:
    public bool LocalBotServer => throw new NotImplementedException();
    public long? BotId => throw new NotImplementedException();
    public event AsyncEventHandler<ApiRequestEventArgs>? OnMakingApiRequest;
    public event AsyncEventHandler<ApiResponseEventArgs>? OnApiResponseReceived;
    public Task<bool> TestApi(CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
