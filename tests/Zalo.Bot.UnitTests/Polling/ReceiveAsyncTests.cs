using System.Net;
using Zalo.Bot.Polling;

namespace Zalo.Bot.UnitTests.Polling;

public class ReceiveAsyncTests : ZaloBotClientTestBase
{
    private static string UpdatesJson(params long[] ids)
        => """{"ok":true,"result":["""
        + string.Join(",", ids.Select(id => $$"""{"update_id":{{id}}}"""))
        + "]}";

    [Fact]
    public async Task ReceivesUpdatesAndRespectsTheCancellationToken()
    {
        MockZaloBotClient bot = new("start-end", "foo");

        using CancellationTokenSource cancellationTokenSource = new();

        int updateCount = 0;
        async Task HandleUpdate(IZaloBotClient botClient, Update update, CancellationToken token)
        {
            updateCount++;
            Assert.NotNull(update.Text);
            Assert.Contains(update.Text, "start end", StringComparison.Ordinal);
            await Task.Delay(10, cancellationTokenSource.Token);
            if (update.Text is "end")
            {
                cancellationTokenSource.Cancel();
            }
        }

        DefaultUpdateHandler updateHandler = new(
            updateHandler: HandleUpdate,
            errorHandler: async (_, _, token) => await Task.Delay(10, token)
        );

        CancellationToken cancellationToken = cancellationTokenSource.Token;
        await bot.ReceiveAsync(updateHandler, cancellationToken: cancellationToken);

        Assert.True(cancellationToken.IsCancellationRequested);
        Assert.Equal(2, updateCount);
        Assert.Equal(1, bot.MessageGroupsLeft);
    }

    [Fact]
    public async Task ReceivesUpdatesAndRespectsGlobalCancellationToken()
    {
        using CancellationTokenSource globalCancelToken = new();
        MockZaloBotClient bot = new(new MockClientOptions
        {
            Messages = ["start-end", "foo"],
            GlobalCancelToken = globalCancelToken.Token,
        });

        using CancellationTokenSource cancellationTokenSource = new();

        int updateCount = 0;
        async Task HandleUpdate(IZaloBotClient botClient, Update update, CancellationToken token)
        {
            updateCount++;
            Assert.NotNull(update.Text);
            Assert.Contains(update.Text, "start end", StringComparison.Ordinal);
            await Task.Delay(10, cancellationTokenSource.Token);
            if (update.Text is "end")
            {
                globalCancelToken.Cancel();
            }
        }

        DefaultUpdateHandler updateHandler = new(
            updateHandler: HandleUpdate,
            errorHandler: async (_, _, _, token) => await Task.Delay(10, token)
        );

        CancellationToken cancellationToken = cancellationTokenSource.Token;
        await bot.ReceiveAsync(updateHandler, cancellationToken: cancellationToken);

        Assert.True(globalCancelToken.IsCancellationRequested);
        Assert.False(cancellationToken.IsCancellationRequested);
        Assert.Equal(2, updateCount);
        Assert.Equal(1, bot.MessageGroupsLeft);
    }

    [Fact]
    public async Task UserExceptionsPropagateToSurfaceWhenRethrown()
    {
        MockZaloBotClient bot = new("foo-bar", "throw");

        int updateCount = 0;
        async Task HandleUpdate(IZaloBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            updateCount++;
            await Task.Delay(10, cancellationToken);
            if (update.Text is "throw")
            {
                throw new InvalidOperationException("Oops");
            }
        }

        DefaultUpdateHandler updateHandler = new(
            updateHandler: HandleUpdate,
            errorHandler: async (_, ex, source, token) =>
            {
                if (source is HandleErrorSource.HandleUpdateError or HandleErrorSource.PollingError) throw ex;
                await Task.Delay(10, token);
            });

        InvalidOperationException ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => bot.ReceiveAsync(updateHandler)
        );
        Assert.Contains("Oops", ex.Message);
        Assert.Equal(3, updateCount);
        Assert.Equal(0, bot.MessageGroupsLeft);
    }

    [Fact]
    public async Task UserExceptionsPassedToErrorHandler()
    {
        using CancellationTokenSource cts = new();
        MockZaloBotClient bot = new("foo-bar", "throw", "stop");

        int updateCount = 0;
        async Task HandleUpdate(IZaloBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            updateCount++;
            await Task.Delay(10, cancellationToken);
            if (update.Text is "throw")
                throw new InvalidOperationException("Oops");
            else if (update.Text is "stop")
                cts.Cancel();
        }

        Exception? gotException = null;
        DefaultUpdateHandler updateHandler = new(
            updateHandler: HandleUpdate,
            errorHandler: async (_, ex, source, token) =>
            {
                Assert.Null(gotException);
                gotException = ex;
                await Task.Delay(10, token);
            });

        await bot.ReceiveAsync(updateHandler, cancellationToken: cts.Token);

        Assert.True(cts.IsCancellationRequested);
        Assert.NotNull(gotException);
        Assert.IsAssignableFrom<InvalidOperationException>(gotException);
        Assert.Contains("Oops", gotException.Message);
        Assert.Equal(4, updateCount);
        Assert.Equal(0, bot.MessageGroupsLeft);
    }

    [Fact]
    public async Task Should_DispatchUpdatesInOrder_AndAdvanceOffset_When_ReceiveAsyncRuns()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson(UpdatesJson(1, 2));
        handler.EnqueueJson(UpdatesJson(3));
        ZaloBotClient client = CreateClient(handler);
        List<long> received = [];
        using CancellationTokenSource cts = new();

        await client.ReceiveAsync(
            (bot, update, ct) =>
            {
                received.Add(update.Id);
                if (received.Count >= 3)
                {
                    cts.Cancel();
                }

                return Task.CompletedTask;
            },
            (bot, ex, ct) => throw new InvalidOperationException("unexpected error", ex),
            new ReceiverOptions { Offset = 1, TimeoutSeconds = 0 },
            cts.Token);

        Assert.Equal([1L, 2L, 3L], received);
        Assert.Contains("\"offset\":1", handler.RequestBodies[0]);
        Assert.Contains("\"offset\":3", handler.RequestBodies[1]);
    }

    [Fact]
    public async Task Should_CallPollingError_AndContinue_When_GetUpdatesFails()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson("""{"ok":false,"error_code":400,"description":"bad request"}""", HttpStatusCode.BadRequest);
        handler.EnqueueJson(UpdatesJson(7));
        ZaloBotClient client = CreateClient(handler);
        List<long> received = [];
        Exception? recorded = null;
        using CancellationTokenSource cts = new();

        await client.ReceiveAsync(
            (bot, update, ct) =>
            {
                received.Add(update.Id);
                cts.Cancel();
                return Task.CompletedTask;
            },
            (bot, ex, ct) =>
            {
                recorded = ex;
                return Task.CompletedTask;
            },
            new ReceiverOptions { Offset = 1, TimeoutSeconds = 0 },
            cts.Token);

        ApiRequestException apiEx = Assert.IsType<ApiRequestException>(recorded);
        Assert.Equal(400, apiEx.ErrorCode);
        Assert.Equal([7L], received);
    }

    [Fact]
    public async Task Should_ReportHandleUpdateError_When_HandlerThrows()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson(UpdatesJson(1));
        ZaloBotClient client = CreateClient(handler);
        List<HandleErrorSource> sources = [];
        using CancellationTokenSource cts = new();

        await client.ReceiveAsync(
            (bot, update, ct) => throw new InvalidOperationException("handler boom"),
            (bot, ex, source, ct) =>
            {
                sources.Add(source);
                cts.Cancel();
                return Task.CompletedTask;
            },
            new ReceiverOptions { TimeoutSeconds = 0 },
            cts.Token);

        Assert.Contains(HandleErrorSource.HandleUpdateError, sources);
        Assert.Equal(1, handler.RequestCount);
    }

    [Fact]
    public async Task Should_DropPendingUpdates_When_OptionEnabled()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson(UpdatesJson(1, 2));
        handler.EnqueueJson(UpdatesJson(3));
        ZaloBotClient client = CreateClient(handler);
        List<long> received = [];
        using CancellationTokenSource cts = new();

        await client.ReceiveAsync(
            (bot, update, ct) =>
            {
                received.Add(update.Id);
                cts.Cancel();
                return Task.CompletedTask;
            },
            (bot, ex, ct) => Task.CompletedTask,
            new ReceiverOptions { Offset = 1, DropPendingUpdates = true, TimeoutSeconds = 0 },
            cts.Token);

        Assert.Equal([3L], received);
        Assert.Contains("\"offset\":1", handler.RequestBodies[0]);
        Assert.Contains("\"offset\":3", handler.RequestBodies[1]);
    }

    [Fact]
    public async Task ReceiveAsync_Generic_ShouldCreateTheHandlerItself()
    {
        GenericReceiveHandler.Reset();
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson(UpdatesJson(10, 11));
        handler.EnqueueJson(UpdatesJson());
        ZaloBotClient client = CreateClient(handler);
        using CancellationTokenSource cts = new();
        GenericReceiveHandler.OnTwoUpdates = () => cts.Cancel();

        await client.ReceiveAsync<GenericReceiveHandler>(new ReceiverOptions { TimeoutSeconds = 0 }, cts.Token)
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal([10L, 11L], GenericReceiveHandler.Ids);
    }

    [Fact]
    public async Task ReceiveAsync_WithPlainActions_ShouldRunUntilCancelled()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson(UpdatesJson(4));
        handler.EnqueueJson(UpdatesJson());
        ZaloBotClient client = CreateClient(handler);
        List<long> seen = [];
        using CancellationTokenSource cts = new();

        Task run = client.ReceiveAsync(
            (_, update, _) =>
            {
                seen.Add(update.Id);
                cts.Cancel();
            },
            (_, _, _) => { },
            new ReceiverOptions { TimeoutSeconds = 0 },
            cts.Token);
        await run.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal([4L], seen);
    }

    [Fact]
    public async Task ReceiveAsync_ShouldReportPollingAndHandlerErrors_WithTheirSource()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson("""{"ok":false,"error_code":500,"description":"server error"}""", HttpStatusCode.InternalServerError);
        handler.EnqueueJson(UpdatesJson(8));
        handler.EnqueueJson(UpdatesJson());
        ZaloBotClient client = CreateClient(handler, o => o.RetryMaxAttempts = 1);
        List<HandleErrorSource> errors = [];
        using CancellationTokenSource cts = new();

        Task run = client.ReceiveAsync(
            (_, _, _) => throw new InvalidOperationException("handler error"),
            (_, _, source, _) =>
            {
                errors.Add(source);
                if (errors.Count == 2)
                {
                    cts.Cancel();
                }

                return Task.CompletedTask;
            },
            new ReceiverOptions { TimeoutSeconds = 0 },
            cts.Token);
        await run.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal([HandleErrorSource.PollingError, HandleErrorSource.HandleUpdateError], errors);
    }

    [Fact]
    public async Task ReceiveAsync_ShouldDropPendingUpdatesFirst_WhenAsked()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson(UpdatesJson(1, 2));
        handler.EnqueueJson(UpdatesJson(3));
        handler.EnqueueJson(UpdatesJson());
        ZaloBotClient client = CreateClient(handler);
        using CancellationTokenSource cts = new();
        RecordingHandler seen = new(stopAfterFirstUpdate: cts);

        await client.ReceiveAsync(seen, new ReceiverOptions { TimeoutSeconds = 0, DropPendingUpdates = true }, cts.Token)
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal([3L], seen.Updates);
    }

    [Fact]
    public async Task ReceiveAsync_ShouldReturnQuietly_WhenCancelledWhileDroppingPendingUpdates()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueDelayed(TimeSpan.FromSeconds(30), UpdatesJson());
        ZaloBotClient client = CreateClient(handler);
        using CancellationTokenSource cts = new(TimeSpan.FromMilliseconds(100));
        RecordingHandler recording = new();

        await client.ReceiveAsync(recording, new ReceiverOptions { DropPendingUpdates = true, TimeoutSeconds = 0 }, cts.Token)
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Empty(recording.Updates);
        Assert.Empty(recording.Errors);
    }

    [Fact]
    public async Task DropPendingUpdates_ShouldReturnNull_WhenNothingIsWaiting()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson(UpdatesJson());
        ZaloBotClient client = CreateClient(handler);

        long? result = await client.DropPendingUpdates();

        Assert.Null(result);
        Assert.Equal(1, handler.RequestCount);
    }

    [Fact]
    public async Task DropPendingUpdates_ShouldAdvanceTheOffsetPastTheLastPendingUpdate()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson(UpdatesJson(5, 6, 9));
        handler.EnqueueJson(UpdatesJson());
        ZaloBotClient client = CreateClient(handler);

        long? next = await client.DropPendingUpdates();

        Assert.Equal(10L, next);
        Assert.Equal(2, handler.RequestCount);
        Assert.Contains("10", handler.RequestBodies[1]);
    }

    private sealed class RecordingHandler(CancellationTokenSource? stopAfterFirstUpdate = null) : IUpdateHandler
    {
        public List<long> Updates { get; } = [];

        public List<HandleErrorSource> Errors { get; } = [];

        public Task HandleUpdateAsync(IZaloBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            Updates.Add(update.Id);
            stopAfterFirstUpdate?.Cancel();
            return Task.CompletedTask;
        }

        public Task HandleErrorAsync(IZaloBotClient botClient, Exception exception, HandleErrorSource source, CancellationToken cancellationToken)
        {
            Errors.Add(source);
            return Task.CompletedTask;
        }
    }

    public sealed class GenericReceiveHandler : IUpdateHandler
    {
        public static List<long> Ids { get; } = [];
        public static Action? OnTwoUpdates { get; set; }

        public static void Reset()
        {
            Ids.Clear();
            OnTwoUpdates = null;
        }

        public Task HandleUpdateAsync(IZaloBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            Ids.Add(update.Id);
            if (Ids.Count >= 2)
            {
                OnTwoUpdates?.Invoke();
            }

            return Task.CompletedTask;
        }

        public Task HandleErrorAsync(IZaloBotClient botClient, Exception exception, HandleErrorSource source, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }
}
