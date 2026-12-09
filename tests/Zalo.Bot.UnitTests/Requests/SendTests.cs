namespace Zalo.Bot.UnitTests.Requests;

public class SendTests : ZaloBotClientTestBase
{
    private const string MessageResult =
        """{"ok":true,"result":{"message_id":"82599fa32f56d00e8941","date":1749632637199}}""";

    private static readonly byte[] SamplePhotoBytes = [1, 2, 3];

    [Fact]
    public async Task Should_SendChatIdAndText_When_SendMessageCalled()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(MessageResult);
        var client = CreateClient(handler);

        var message = await client.SendMessage("5128471675483426707", "Hello bot");

        Assert.Equal("82599fa32f56d00e8941", message.MessageId);
        Assert.Equal(1749632637199, message.Date);
        Assert.NotNull(message.RawJson);
        Assert.Contains("82599fa32f56d00e8941", message.RawJson);
        Assert.Equal($"{BotUrl}/sendMessage", handler.RequestUrls[0]);
        Assert.Equal("application/json", handler.Requests[0].Content!.Headers.ContentType!.MediaType);
        var body = handler.RequestBodies[0];
        Assert.Contains("\"chat_id\":\"5128471675483426707\"", body);
        Assert.Contains("\"text\":\"Hello bot\"", body);
        Assert.DoesNotContain("parse_mode", body);
    }

    [Fact]
    public async Task Should_IncludeParseMode_When_SendMessageWithMarkdown()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(MessageResult);
        var client = CreateClient(handler);

        await client.SendMessage("123", "**hi**", parseMode: "markdown");

        Assert.Contains("\"parse_mode\":\"markdown\"", handler.RequestBodies[0]);
    }

    [Fact]
    public async Task Should_IncludeTextStyles_When_SendMessageWithStyleRuns()
    {
        // Docs bot.zapps.me/docs/apis/sendMessage: text_styles = [{start, len, st[]}], offset theo UTF-16 code units
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(MessageResult);
        var client = CreateClient(handler);

        await client.SendMessage("123", "Xin chào bạn", textStyles:
        [
            TextStyle.Of(0, 7, TextStyleCode.Bold, TextStyleCode.ColorRed),
            TextStyle.Of(9, 3, TextStyleCode.Italic),
        ]);

        var body = handler.RequestBodies[0];
        Assert.Contains("\"text_styles\":", body);
        Assert.Contains("{\"start\":0,\"len\":7,\"st\":[\"b\",\"c_db342e\"]}", body);
        Assert.Contains("{\"start\":9,\"len\":3,\"st\":[\"i\"]}", body);
    }

    [Fact]
    public async Task Should_OmitTextStyles_When_SendMessageWithoutStyleRuns()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(MessageResult);
        var client = CreateClient(handler);

        await client.SendMessage("123", "plain");

        Assert.DoesNotContain("text_styles", handler.RequestBodies[0]);
    }

    [Fact]
    public async Task Should_ThrowLocally_When_TextIsLongerThan2000Characters()
    {
        var handler = new FakeHttpMessageHandler();
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => client.SendMessage("123", new string('a', 2001)));

        Assert.Equal("text", exception.ParamName);
        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task Should_ThrowLocally_When_TextIsEmpty()
    {
        var handler = new FakeHttpMessageHandler();
        var client = CreateClient(handler);

        await Assert.ThrowsAsync<ArgumentException>(() => client.SendMessage("123", string.Empty));

        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task Should_SendPhotoUrl_When_SendPhotoCalled()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(MessageResult);
        var client = CreateClient(handler);

        await client.SendPhoto("123", "https://example.com/photo.jpg");

        Assert.Equal($"{BotUrl}/sendPhoto", handler.RequestUrls[0]);
        Assert.Contains("\"photo\":\"https://example.com/photo.jpg\"", handler.RequestBodies[0]);
    }

    [Fact]
    public async Task Should_SendStickerId_When_SendStickerCalled()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(MessageResult);
        var client = CreateClient(handler);

        await client.SendSticker("123", "sticker-id-1");

        Assert.Equal($"{BotUrl}/sendSticker", handler.RequestUrls[0]);
        Assert.Contains("\"sticker\":\"sticker-id-1\"", handler.RequestBodies[0]);
    }

    [Fact]
    public async Task Should_SendVoiceUrl_When_SendVoiceCalled()
    {
        // Docs apis/sendVoice: field là voice_url — bắt buộc .aac, tối đa 16MB, hỗ trợ chat 1-1 và nhóm
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(MessageResult);
        var client = CreateClient(handler);

        await client.SendVoice("123", "https://example.com/voice.aac");

        Assert.Equal($"{BotUrl}/sendVoice", handler.RequestUrls[0]);
        Assert.Contains("\"voice_url\":\"https://example.com/voice.aac\"", handler.RequestBodies[0]);
    }

    [Fact]
    public async Task Should_ThrowLocally_When_PhotoCaptionIsLongerThan2000Characters()
    {
        var handler = new FakeHttpMessageHandler();
        var client = CreateClient(handler);
        var tooLong = new string('c', 2001);

        var urlEx = await Assert.ThrowsAsync<ArgumentException>(() =>
            client.SendPhoto("123", "https://example.com/photo.jpg", caption: tooLong));
        var fileEx = await Assert.ThrowsAsync<ArgumentException>(() =>
            client.SendPhoto("123", InputFile.FromBytes(SamplePhotoBytes, "photo.jpg"), caption: tooLong));

        Assert.Equal("caption", urlEx.ParamName);
        Assert.Equal("caption", fileEx.ParamName);
        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task Should_SendPhotoWithCaption_When_CaptionGiven()
    {
        // Docs apis/sendPhoto: caption 1–2000 ký tự, tùy chọn
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(MessageResult);
        var client = CreateClient(handler);

        await client.SendPhoto("123", "https://example.com/photo.jpg", caption: "Anh minh hoa");

        Assert.Contains("\"photo\":\"https://example.com/photo.jpg\"", handler.RequestBodies[0]);
        Assert.Contains("\"caption\":\"Anh minh hoa\"", handler.RequestBodies[0]);
    }

    [Fact]
    public async Task Should_OmitCaption_When_SendPhotoWithoutCaption()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(MessageResult);
        var client = CreateClient(handler);

        await client.SendPhoto("123", "https://example.com/photo.jpg");

        Assert.DoesNotContain("caption", handler.RequestBodies[0]);
    }

    [Fact]
    public async Task Should_ThrowBeforeSending_When_SecretTokenOutsideDocumentedRange()
    {
        // Docs apis/setWebhook: secret_token 8–256 ký tự — validate tại client, không gửi request
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(MessageResult);
        var client = CreateClient(handler);

        await Assert.ThrowsAsync<ArgumentException>(() => client.SetWebhook("https://app.example.com/hook", "short"));
        await Assert.ThrowsAsync<ArgumentException>(() => client.SetWebhook("https://app.example.com/hook", new string('x', 257)));
        await Assert.ThrowsAsync<ArgumentException>(() => client.SetWebhook("https://app.example.com/hook"));

        Assert.Equal(0, handler.RequestCount); // không request nào được gửi
    }

    [Fact]
    public async Task Should_ReturnTrue_When_SendChatActionTyping()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":true}""");
        var client = CreateClient(handler);

        var result = await client.SendChatAction("123", ChatAction.Typing);

        Assert.True(result);
        Assert.Equal($"{BotUrl}/sendChatAction", handler.RequestUrls[0]);
        Assert.Contains("\"action\":\"typing\"", handler.RequestBodies[0]);
    }

    [Fact]
    public async Task Should_ParseVerification_When_SetWebhookSucceeds()
    {
        // Sample docs bot.zapps.me: setWebhook trả result kèm verification block
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""
            {"ok":true,"result":{"url":"https://zalo.tannhatcms.io.vn/api/webhook/zalo/1","updated_at":1789021705096,"verification":{"ok":true,"url":"https://zalo.tannhatcms.io.vn/api/webhook/zalo/1","outcome":"webhook.ok","hint":"Your endpoint responded successfully."}},"error_code":0}
            """);
        var client = CreateClient(handler);

        var result = await client.SetWebhook("https://zalo.tannhatcms.io.vn/api/webhook/zalo/1", "s3cret-t0ken");

        Assert.Equal("https://zalo.tannhatcms.io.vn/api/webhook/zalo/1", result.Url);
        Assert.Equal(1789021705096, result.UpdatedAt);
        Assert.NotNull(result.Verification);
        Assert.True(result.Verification.Ok);
        Assert.Equal("webhook.ok", result.Verification.Outcome);
        var body = handler.RequestBodies[0];
        Assert.Contains("\"url\":\"https://zalo.tannhatcms.io.vn/api/webhook/zalo/1\"", body);
        Assert.Contains("\"secret_token\":\"s3cret-t0ken\"", body);
    }

    [Fact]
    public async Task Should_ParseVerificationFailure_When_EndpointRejectedByWaf()
    {
        // Endpoint bị chặn (Cloudflare 403): API call vẫn ok=true nhưng verification.ok=false
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""
            {"ok":true,"result":{"url":"https://zalo.tannhatcms.io.vn/api/webhook/zalo/1","updated_at":1789021753697,"verification":{"ok":false,"url":"https://zalo.tannhatcms.io.vn/api/webhook/zalo/1","outcome":"webhook.http.403","hint":"Your server or CDN rejected the request with 403. Check WAF / Cloudflare rules, any IP allowlist, and that the User-Agent \"Java/<version>\" is permitted."}},"error_code":0}
            """);
        var client = CreateClient(handler);

        var result = await client.SetWebhook("https://zalo.tannhatcms.io.vn/api/webhook/zalo/1", "s3cret-t0ken");

        Assert.NotNull(result.Verification);
        Assert.False(result.Verification.Ok);
        Assert.Equal("webhook.http.403", result.Verification.Outcome);
        Assert.False(string.IsNullOrWhiteSpace(result.Verification.Hint));
    }

    [Fact]
    public async Task Should_TolerateMissingVerification_When_SetWebhookOkWithoutResult()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true}""");
        var client = CreateClient(handler);

        var result = await client.SetWebhook("https://app.example.com/hook", "s3cret-t0ken");

        Assert.Null(result.Verification);
    }

    [Fact]
    public async Task Should_SendSecretToken_When_SetWebhookWithSecret()
    {
        // Docs apis/setWebhook: secret_token BẮT BUỘC 8–256 ký tự — client validate trước khi gửi
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":true}""");
        var client = CreateClient(handler);

        await client.SetWebhook("https://app.example.com/hook", "s3cret-t0ken");

        Assert.Contains("\"secret_token\":\"s3cret-t0ken\"", handler.RequestBodies[0]);
    }

    [Fact]
    public async Task Should_NotContainToken_When_SendFailsWith400()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson($$"""{"ok":false,"error_code":400,"description":"chat not found for {{AccessToken}}"}""");
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<ApiRequestException>(() => client.SendMessage("123", "hello"));

        Assert.Equal(400, exception.ErrorCode);
        Assert.Equal(ZaloErrorCategory.NonRetryable, exception.Category);
        Assert.DoesNotContain(AccessToken, exception.Message);
    }

    [Fact]
    public async Task Should_SendChatIdAsString_When_ChatIdIsNumeric()
    {
        // Zalo chat_id is a string on the wire even for numeric ids
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(MessageResult);
        var client = CreateClient(handler);

        await client.SendMessage("5128471675483426707", "hi");

        Assert.Matches("\"chat_id\":\"5128471675483426707\"", handler.RequestBodies[0]);
    }

    [Fact]
    public async Task Should_PostToTestWebhook_When_TestWebhookCalled()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":{"ok":true,"url":"https://app.example.com/hook","outcome":"webhook.ok","hint":"ok"}}""");
        var client = CreateClient(handler);

        var verification = await client.TestWebhook();

        Assert.Equal($"{BotUrl}/testWebhook", handler.RequestUrls[0]);
        Assert.Equal(HttpMethod.Post, handler.Requests[0].Method);
        Assert.True(verification.Ok);
        Assert.Equal("https://app.example.com/hook", verification.Url);
        Assert.Equal(WebhookOutcome.Ok, verification.Outcome);
    }

    [Fact]
    public async Task Should_ReturnTrue_When_DeleteWebhookReturnsBooleanOrClearedUrlObject()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":true}""");
        handler.EnqueueJson("""{"ok":true,"result":{"url":"","updated_at":1749632637199}}""");
        var client = CreateClient(handler);

        var boolResult = await client.DeleteWebhook();
        var objectResult = await client.DeleteWebhook();

        Assert.True(boolResult);
        Assert.True(objectResult);
        Assert.Equal($"{BotUrl}/deleteWebhook", handler.RequestUrls[0]);
        Assert.Equal(HttpMethod.Post, handler.Requests[0].Method);
    }
}
