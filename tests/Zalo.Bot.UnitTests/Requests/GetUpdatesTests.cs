namespace Zalo.Bot.UnitTests.Requests;

public class GetUpdatesTests : ZaloBotClientTestBase
{
    private static string UpdatesJson(params long[] ids)
        => """{"ok":true,"result":["""
        + string.Join(",", ids.Select(id => $$"""{"update_id":{{id}}}"""))
        + "]}";

    [Fact]
    public async Task Should_ParseUpdatesArray_When_GetUpdatesReturnsStandardUpdates()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(
            """
            {"ok":true,"result":[
              {"update_id":1,"message":{"message_id":"m1","date":1749632637199,"chat":{"id":"5128471675483426707"},"from":{"id":"5128471675483426707","display_name":"Kiet"},"text":"hello bot"}},
              {"update_id":2,"message":{"message_id":"m2","chat":{"id":"g1"},"from":{"id":"u2","display_name":"Ana"},"photo":{"url":"https://cdn.example.com/p.jpg"}}},
              {"update_id":3,"message":{"message_id":"m3","chat":{"id":"g1"},"from":{"id":"u3"},"voice_url":"https://cdn.example.com/v.ogg"}},
              {"update_id":4,"message":{"message_id":"m4","chat":{"id":"g1"},"from":{"id":"u4"},"sticker":"https://cdn.example.com/s.png"}}
            ]}
            """);
        var client = CreateClient(handler);

        var updates = await client.GetUpdates(offset: 0);

        Assert.Equal(4, updates.Length);

        Assert.Equal(1, updates[0].Id);
        Assert.Equal(ContentType.Text, updates[0].ContentType);
        Assert.Equal("hello bot", updates[0].Text);
        Assert.Equal("5128471675483426707", updates[0].ChatId);
        Assert.Equal("5128471675483426707", updates[0].FromUserId);
        Assert.Equal("Kiet", updates[0].FromDisplayName);
        Assert.Equal("m1", updates[0].Message!.MessageId);
        Assert.Equal(1749632637199, updates[0].Message!.Date);

        Assert.Equal(ContentType.Photo, updates[1].ContentType);
        Assert.Equal("https://cdn.example.com/p.jpg", updates[1].MediaUrl);

        Assert.Equal(ContentType.Voice, updates[2].ContentType);
        Assert.Equal("https://cdn.example.com/v.ogg", updates[2].MediaUrl);

        Assert.Equal(ContentType.Sticker, updates[3].ContentType);
        Assert.Equal("https://cdn.example.com/s.png", updates[3].MediaUrl);
    }

    [Fact]
    public async Task Should_ParseSingleEventObject_When_GetUpdatesReturnsObject()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(
            """
            {"ok":true,"result":{"event_name":"message.text.received","message":{"message_id":"m1","chat":{"id":"c1"},"from":{"id":"u1"},"text":"single"}}}
            """);
        var client = CreateClient(handler);

        var updates = await client.GetUpdates();

        var update = Assert.Single(updates);
        Assert.Equal("message.text.received", update.EventName);
        Assert.Equal(ContentType.Text, update.ContentType);
        Assert.Equal("single", update.Text);
    }

    [Fact]
    public async Task Should_ReturnEmptyArray_When_GetUpdatesReturnsNonArray()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":null}""");
        var client = CreateClient(handler);

        var updates = await client.GetUpdates();

        Assert.Empty(updates);
    }

    [Fact]
    public async Task Should_IncludeOffsetAndLimitInBody_When_GetUpdatesWithOffset()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":[]}""");
        var client = CreateClient(handler);

        await client.GetUpdates(offset: 42, timeoutSeconds: 0, limit: 100);

        var body = handler.RequestBodies[0];
        Assert.Contains("\"offset\":42", body);
        Assert.Contains("\"limit\":100", body);
        Assert.DoesNotContain("timeout", body);
    }

    [Fact]
    public async Task Should_IncludeTimeoutInBody_When_LongPolling()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":[]}""");
        var client = CreateClient(handler);

        await client.GetUpdates(offset: 5, timeoutSeconds: 25, limit: 50);

        var body = handler.RequestBodies[0];
        Assert.Contains("\"offset\":5", body);
        Assert.Contains("\"timeout\":25", body);
        Assert.Contains("\"limit\":50", body);
    }

    [Fact]
    public async Task Should_UseUpdateIdPlusOneOffset_When_OffsetFollowsLastUpdate()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":[{"update_id":41,"message":{"message_id":"m41","chat":{"id":"c"},"from":{"id":"u"},"text":"x"}}]}""");
        handler.EnqueueJson("""{"ok":true,"result":[]}""");
        var client = CreateClient(handler);

        var updates = await client.GetUpdates();
        var lastId = updates[^1].Id;
        await client.GetUpdates(offset: lastId + 1);

        Assert.Contains("\"offset\":42", handler.RequestBodies[1]);
    }

    [Fact]
    public async Task DropPendingUpdates_ShouldReturnNull_WhenNothingIsWaiting()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(UpdatesJson());
        var client = CreateClient(handler);

        Assert.Null(await client.DropPendingUpdates());
        Assert.Equal(1, handler.RequestCount);
    }

    [Fact]
    public async Task DropPendingUpdates_ShouldAdvanceTheOffsetPastTheLastPendingUpdate()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(UpdatesJson(5, 6, 9));
        handler.EnqueueJson(UpdatesJson());
        var client = CreateClient(handler);

        var next = await client.DropPendingUpdates();

        Assert.Equal(10, next);
        Assert.Equal(2, handler.RequestCount);
        Assert.Contains("10", handler.RequestBodies[1]);
    }
}
