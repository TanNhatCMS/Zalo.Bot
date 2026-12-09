namespace Zalo.Bot.UnitTests.Requests;

public class ClientEventsTests : ZaloBotClientTestBase
{
    [Fact]
    public async Task Client_ShouldRaiseBothApiEventsToEveryHandler()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":{"id":"42"}}""");
        var client = CreateClient(handler);
        var requests = 0;
        var responses = 0;
        client.OnMakingApiRequest += (_, args, _) =>
        {
            requests++;
            Assert.NotNull(args.Request);
            return ValueTask.CompletedTask;
        };
        client.OnMakingApiRequest += (_, _, _) =>
        {
            requests++;
            return ValueTask.CompletedTask;
        };
        client.OnApiResponseReceived += (_, args, _) =>
        {
            responses++;
            Assert.NotNull(args.ResponseMessage);
            Assert.NotNull(args.ApiResponse);
            Assert.True(args.ApiResponse.Ok);
            return ValueTask.CompletedTask;
        };
        client.OnApiResponseReceived += (_, _, _) =>
        {
            responses++;
            return ValueTask.CompletedTask;
        };

        await client.GetMe();

        Assert.Equal(2, requests);
        Assert.Equal(2, responses);
    }

    [Fact]
    public async Task Client_ShouldCancelInFlightRequest_When_GlobalCancelTokenIsCanceled()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueDelayed(TimeSpan.FromSeconds(10), """{"ok":true,"result":{"id":"42"}}""");
        using var globalCts = new CancellationTokenSource();
        var options = new ZaloBotClientOptions(AccessToken, "http://test.local");
        var client = new ZaloBotClient(options, new HttpClient(handler), globalCts.Token);

        Assert.Equal(globalCts.Token, client.GlobalCancelToken);

        globalCts.CancelAfter(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetMe());
    }
}
