using System.Net;

namespace Zalo.Bot.UnitTests.Exceptions;

/// <summary>Phản hồi lệch chuẩn từ Zalo: SDK phải ném lỗi có tên/kèm trích đoạn đã che token, hoặc ánh xạ lỏng thay vì sập.</summary>
public class ResponseEdgeCaseTests : ZaloBotClientTestBase
{
    private static (ZaloBotClient Client, FakeHttpMessageHandler Handler) ClientWith(params string[] bodies)
    {
        var handler = new FakeHttpMessageHandler();
        foreach (var body in bodies)
        {
            handler.EnqueueJson(body);
        }

        return (CreateClient(handler), handler);
    }

    [Fact]
    public async Task Response_ShouldBeRejected_WhenTheBodyIsNotAJsonObject()
    {
        var (client, _) = ClientWith($"[\"{AccessToken}\"]");

        var ex = await Assert.ThrowsAsync<InvalidJsonException>(() => client.GetMe());

        Assert.Contains("not a JSON object", ex.Message);
        Assert.DoesNotContain(AccessToken, ex.BodyExcerpt ?? string.Empty);
    }

    [Fact]
    public async Task Response_ShouldBeRejected_WhenItIsNotValidJsonAtAll()
    {
        var (client, _) = ClientWith("<html>502 Bad Gateway</html>");

        await Assert.ThrowsAsync<InvalidJsonException>(() => client.GetMe());
    }

    [Fact]
    public async Task Response_ShouldBeRejected_WhenItHasNoWrapperFields()
    {
        var (client, _) = ClientWith("""{"something":"else"}""");

        var ex = await Assert.ThrowsAsync<InvalidJsonException>(() => client.GetMe());

        Assert.Contains("getMe", ex.Message);
        Assert.Contains("not a valid API wrapper", ex.Message);
    }

    [Fact]
    public async Task Results_ShouldFallBackToEmptyObjects_WhenThePayloadIsNotAnObject()
    {
        var (client, _) = ClientWith("""{"ok":true,"result":5}""", """{"ok":true,"result":"x"}""");

        var me = await client.GetMe();
        var message = await client.SendMessage(1, "xin chào");

        Assert.Equal(string.Empty, me.Id);
        Assert.Null(message.MessageId);
    }

    [Fact]
    public async Task Bool_ShouldBeReadLeniently_FromStringsNumbersAndOtherShapes()
    {
        var (client, _) = ClientWith(
            """{"ok":true,"result":"true"}""",
            """{"ok":true,"result":"nope"}""",
            """{"ok":true,"result":1}""",
            """{"ok":true,"result":0}""",
            """{"ok":true,"result":{"a":1}}""",
            """{"ok":true}""");

        Assert.True(await client.SendChatAction("123", ChatAction.Typing));
        Assert.False(await client.SendChatAction("123", ChatAction.Typing));
        Assert.True(await client.SendChatAction("123", ChatAction.Typing));
        Assert.False(await client.SendChatAction("123", ChatAction.Typing));
        Assert.False(await client.SendChatAction("123", ChatAction.Typing));
        Assert.True(await client.SendChatAction("123", ChatAction.Typing)); // ok=true không có result nghĩa là thành công
    }

    [Fact]
    public async Task TestWebhook_ShouldHandleLenientAndMissingResultPayloads()
    {
        var (client, _) = ClientWith(
            """{"ok":true}""",
            """{"ok":true,"result":{"ok":"true","url":"https://app.example.com/hook","outcome":"webhook.ok","hint":"ok"}}""",
            """{"ok":true,"result":{"ok":0,"url":"https://app.example.com/hook","outcome":"webhook.http.5xx"}}""",
            """{"ok":true,"result":"true"}""",
            """{"ok":true,"result":false}""");

        var missingResult = await client.TestWebhook();
        Assert.True(missingResult.Ok);
        Assert.Null(missingResult.Url);
        Assert.Null(missingResult.Outcome);

        var stringOk = await client.TestWebhook();
        Assert.True(stringOk.Ok);
        Assert.Equal("https://app.example.com/hook", stringOk.Url);
        Assert.Equal(WebhookOutcome.Ok, stringOk.Outcome);
        Assert.Equal("ok", stringOk.Hint);

        var numericZeroOk = await client.TestWebhook();
        Assert.False(numericZeroOk.Ok);
        Assert.Equal(WebhookOutcome.Http5xx, numericZeroOk.Outcome);

        var bareStringResult = await client.TestWebhook();
        Assert.True(bareStringResult.Ok);

        var bareFalseResult = await client.TestWebhook();
        Assert.False(bareFalseResult.Ok);
    }

    [Fact]
    public async Task Fields_ShouldBeReadLeniently_FromStringsAndNumbers()
    {
        var (client, _) = ClientWith(
            """{"ok":true,"result":{"id":12345,"account_name":"a","can_join_groups":"true"}}""",
            """{"ok":true,"result":{"id":"9","can_join_groups":"không rõ"}}""");

        var numericId = await client.GetMe();
        var badFlag = await client.GetMe();

        Assert.Equal("12345", numericId.Id);
        Assert.True(numericId.CanJoinGroups);
        Assert.Null(badFlag.CanJoinGroups);
    }

    [Fact]
    public async Task WebhookInfo_ShouldReadStringEncodedNumbers()
    {
        var (client, _) = ClientWith("""{"ok":true,"result":{"pending_update_count":"7","last_error_date":"1700000000"}}""");

        var info = await client.GetWebhookInfo();

        Assert.NotNull(info);
        Assert.Equal(7, info.PendingUpdateCount);
        Assert.Equal(new DateTime(2023, 11, 14, 22, 13, 20, DateTimeKind.Utc), info.LastErrorDate);
    }

    [Fact]
    public async Task ErrorResponse_ShouldBeRaised_WithoutLeakingTheToken()
    {
        var (client, _) = ClientWith($$"""{"ok":false,"error_code":400,"description":"invalid token {{AccessToken}}"}""");

        var ex = await Assert.ThrowsAsync<ApiRequestException>(() => client.GetMe());

        Assert.DoesNotContain(AccessToken, ex.Message);
    }

    [Fact]
    public async Task AResponseThatBreaksMidTransfer_ShouldBeReportedAsANetworkError_WithoutLeakingTheToken()
    {
        var handler = new FakeHttpMessageHandler();
        handler.Enqueue(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new FailingContent() });
        var client = CreateClient(handler, o => o.RetryMaxAttempts = 1);

        var ex = await Assert.ThrowsAsync<ZaloBotNetworkException>(() => client.GetMe());

        Assert.DoesNotContain(AccessToken, ex.Message);
        Assert.Contains("request failed", ex.Message);
    }

    [Fact]
    public async Task AStalledResponse_ShouldTimeOut()
    {
        var handler = new FakeHttpMessageHandler();
        handler.Enqueue(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new SlowContent() });
        var client = CreateClient(handler, o =>
        {
            o.RetryMaxAttempts = 1;
            o.TimeoutSeconds = 1;
        });

        var ex = await Assert.ThrowsAsync<ZaloBotNetworkException>(() => client.GetMe());

        Assert.Contains("timed out", ex.Message);
    }

    private sealed class FailingContent : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
            => throw new HttpRequestException($"đứt kết nối khi đọc {AccessToken}");

        protected override bool TryComputeLength(out long length)
        {
            length = -1;
            return false;
        }

        protected override Task<Stream> CreateContentReadStreamAsync()
            => throw new HttpRequestException($"đứt kết nối khi đọc {AccessToken}");
    }

    private sealed class SlowContent : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
            => Task.Delay(TimeSpan.FromSeconds(30));

        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken)
            => Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);

        protected override bool TryComputeLength(out long length)
        {
            length = -1;
            return false;
        }
    }
}
