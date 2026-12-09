namespace Zalo.Bot.UnitTests.Requests;

public class WebhookInfoTests : ZaloBotClientTestBase
{
    [Fact]
    public async Task WebhookInfo_ShouldMapEveryField_AndYieldNullForANonObject()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":{"url":"https://x/hook","pending_update_count":3,"last_error_message":"boom","last_error_date":1700000000,"updated_at":1789021705096}}""");
        handler.EnqueueJson("""{"ok":true,"result":{"url":"https://x/hook","last_error_date":0}}""");
        handler.EnqueueJson("""{"ok":true,"result":"không phải object"}""");
        var client = CreateClient(handler);

        var full = await client.GetWebhookInfo();
        var partial = await client.GetWebhookInfo();
        var none = await client.GetWebhookInfo();

        Assert.Equal($"{BotUrl}/getWebhookInfo", handler.RequestUrls[0]);
        Assert.Equal(HttpMethod.Get, handler.Requests[0].Method);

        Assert.NotNull(full);
        Assert.Equal("https://x/hook", full.Url);
        Assert.Equal(3, full.PendingUpdateCount);
        Assert.Equal("boom", full.LastErrorMessage);
        Assert.Equal(new DateTime(2023, 11, 14, 22, 13, 20, DateTimeKind.Utc), full.LastErrorDate);
        Assert.Equal(1789021705096, full.UpdatedAt);

        Assert.NotNull(partial);
        Assert.Null(partial.PendingUpdateCount);
        Assert.Null(partial.LastErrorDate); // mốc 0 nghĩa là chưa từng lỗi
        Assert.Null(partial.UpdatedAt);

        Assert.Null(none);
    }
}
