using Zalo.Bot.Polling;

namespace Zalo.Bot.UnitTests.Polling;

public class StartReceivingTests : ZaloBotClientTestBase
{
    private static string UpdatesJson(params long[] ids)
        => """{"ok":true,"result":["""
        + string.Join(",", ids.Select(id => $$"""{"update_id":{{id}}}"""))
        + "]}";

    [Fact]
    public async Task Should_StopReceiving_When_Cancelled()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson(UpdatesJson(1));
        handler.EnqueueJson(UpdatesJson());
        ZaloBotClient client = CreateClient(handler);
        List<long> received = [];
        TaskCompletionSource receivedTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using CancellationTokenSource cts = new();

        client.StartReceiving(
            (bot, update, ct) =>
            {
                received.Add(update.Id);
                receivedTcs.TrySetResult();
                return Task.CompletedTask;
            },
            (bot, ex, ct) => { cts.Cancel(); return Task.CompletedTask; },
            new ReceiverOptions { TimeoutSeconds = 0 },
            cts.Token);

        await receivedTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await cts.CancelAsync();
        Assert.Contains(1L, received);
    }

    [Fact]
    public async Task Should_StartEventReceivingOnSubscribe_AndStopOnUnsubscribe()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson(UpdatesJson(1));
        ZaloBotClient client = CreateClient(handler);
        List<long> received = [];
        TaskCompletionSource receivedTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);

        ZaloBotClient.OnUpdateHandler onUpdate = update =>
        {
            received.Add(update.Id);
            receivedTcs.TrySetResult();
            return Task.CompletedTask;
        };

        client.OnUpdate += onUpdate;

        await receivedTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

        client.OnUpdate -= onUpdate; // last subscriber unsubscribes -> StopEventReceiving
        Assert.Contains(1L, received);
    }

    [Fact]
    public async Task StartReceiving_Generic_ShouldCreateTheHandlerItself()
    {
        GenericHandler.Reset();
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson(UpdatesJson(1));
        handler.EnqueueJson(UpdatesJson());
        ZaloBotClient client = CreateClient(handler);
        using CancellationTokenSource cts = new();

        client.StartReceiving<GenericHandler>(new ReceiverOptions { TimeoutSeconds = 0 }, cts.Token);
        await GenericHandler.Received.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await cts.CancelAsync();

        Assert.Contains(1L, GenericHandler.Ids);
    }

    [Fact]
    public async Task StartReceiving_WithPlainActions_ShouldDispatchUpdatesAndErrors()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson(UpdatesJson(3));
        handler.EnqueueJson(UpdatesJson());
        ZaloBotClient client = CreateClient(handler);
        List<long> seen = [];
        TaskCompletionSource got = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using CancellationTokenSource cts = new();

        client.StartReceiving(
            (_, update, _) =>
            {
                seen.Add(update.Id);
                got.TrySetResult();
            },
            (_, _, _) => { },
            new ReceiverOptions { TimeoutSeconds = 0 },
            cts.Token);
        await got.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await cts.CancelAsync();

        Assert.Equal([3L], seen);
    }

    [Fact]
    public async Task StartReceiving_ShouldReportAFatalError_WhenDroppingPendingUpdatesFails()
    {
        RecordingHandler recording = new();
        // Empty handler queue: getUpdates in DropPendingUpdates throws InvalidOperationException -> FatalError.
        ZaloBotClient client = CreateClient(new FakeHttpMessageHandler());

        client.StartReceiving(recording, new ReceiverOptions { DropPendingUpdates = true, TimeoutSeconds = 0 });
        await recording.Done.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal([HandleErrorSource.FatalError], recording.Errors);
    }

    private sealed class RecordingHandler : IUpdateHandler
    {
        public List<HandleErrorSource> Errors { get; } = [];

        public TaskCompletionSource Done { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task HandleUpdateAsync(IZaloBotClient botClient, Update update, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task HandleErrorAsync(IZaloBotClient botClient, Exception exception, HandleErrorSource source, CancellationToken cancellationToken)
        {
            Errors.Add(source);
            Done.TrySetResult();
            return Task.CompletedTask;
        }
    }

    public sealed class GenericHandler : IUpdateHandler
    {
        public static List<long> Ids { get; } = [];

        public static TaskCompletionSource Received { get; private set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public static void Reset()
        {
            Ids.Clear();
            Received = new(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        public Task HandleUpdateAsync(IZaloBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            Ids.Add(update.Id);
            Received.TrySetResult();
            return Task.CompletedTask;
        }

        public Task HandleErrorAsync(IZaloBotClient botClient, Exception exception, HandleErrorSource source, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }
}
