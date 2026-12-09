namespace Zalo.Bot.UnitTests.Serialization;

public class UpdateSerializationTests
{
    [Fact]
    public void Should_MapUnknownContentType_When_WebhookPayloadHasUnknownMedia()
    {
        Update update = ParseWebhook("""{"update_id":9,"message":{"message_id":"m9","from":{"id":"u9"},"fancy_new_media":{"url":"https://x"}}}""");

        Assert.Equal(9, update.Id);
        Assert.Equal(ContentType.Unknown, update.ContentType);
        Assert.Null(update.MediaUrl);
    }

    [Fact]
    public void Should_UnwrapResultAndParseEventName_When_WebhookPayloadFollowsOfficialDocs()
    {
        Update update = ParseWebhook("""
            {"ok":true,"result":{"event_name":"message.text.received","message":{"from":{"id":"6ede9afa","display_name":"Ted","is_bot":false},"chat":{"id":"6ede9afa","chat_type":"PRIVATE"},"text":"Xin chào","message_id":"2d758cb5","date":1750316131602}}}
            """);

        Assert.Equal("message.text.received", update.EventName);
        Assert.Equal(ContentType.Text, update.ContentType);
        Assert.Equal("Xin chào", update.Text);
        Assert.Equal("6ede9afa", update.ChatId);
        Assert.Equal("6ede9afa", update.FromUserId);
        Assert.Equal("Ted", update.FromDisplayName);
        Assert.Equal("2d758cb5", update.Message!.MessageId);
    }

    [Fact]
    public void Should_ParseEventNameOnly_When_WebhookSendsUnsupportedEvent()
    {
        Update update = ParseWebhook("""{"ok":true,"result":{"event_name":"message.unsupported.received"}}""");

        Assert.Equal("message.unsupported.received", update.EventName);
        Assert.Equal(ContentType.Unknown, update.ContentType);
    }

    [Fact]
    public void Should_ParseVoiceUrlAndStickerUrl_When_WebhookSendsDocsFieldNames()
    {
        Update voice = ParseWebhook("""{"ok":true,"result":{"event_name":"message.voice.received","message":{"message_id":"v1","chat":{"id":"c"},"from":{"id":"u"},"voice_url":"https://s1.zalo.me/a.mp3"}}}""");
        Assert.Equal(ContentType.Voice, voice.ContentType);
        Assert.Equal("https://s1.zalo.me/a.mp3", voice.MediaUrl);

        Update sticker = ParseWebhook("""{"ok":true,"result":{"event_name":"message.sticker.received","message":{"message_id":"s1","chat":{"id":"c"},"from":{"id":"u"},"sticker":"cat-sticker-id","url":"https://stickers.zaloapp.com/cat.png"}}}""");
        Assert.Equal(ContentType.Sticker, sticker.ContentType);
        Assert.Equal("https://stickers.zaloapp.com/cat.png", sticker.MediaUrl);
    }

    [Fact]
    public void Should_MapUnknownContentType_When_WebhookPayloadMissingMessage()
    {
        Update update = ParseWebhook("""{"update_id":10,"callback_query":{"id":"x"}}""");

        Assert.Equal(10, update.Id);
        Assert.Equal(ContentType.Unknown, update.ContentType);
        Assert.Null(update.ChatId);
        Assert.Null(update.FromUserId);
    }

    [Fact]
    public void Should_MapUnknownUpdate_When_WebhookPayloadIsEmptyArray()
    {
        Update update = ParseWebhook("[]");

        Assert.Equal(0, update.Id);
        Assert.Equal(ContentType.Unknown, update.ContentType);
    }

    [Fact]
    public void Should_MapUnknownUpdate_When_WebhookPayloadIsEmptyObject()
    {
        Update update = ParseWebhook("{}");

        Assert.Equal(0, update.Id);
        Assert.Equal(ContentType.Unknown, update.ContentType);
    }

    [Fact]
    public void Should_MapEditedMessage_When_WebhookPayloadUsesEditedMessage()
    {
        Update update = ParseWebhook("""{"update_id":11,"edited_message":{"message_id":"m11","chat":{"id":"c1"},"from":{"id":"u1","username":"@kiet"},"text":"edited"}}""");

        Assert.Equal(11, update.Id);
        Assert.Equal("edited", update.Text);
        Assert.Equal(ContentType.Text, update.ContentType);
        Assert.Equal("c1", update.ChatId);
        Assert.Equal("@kiet", update.FromDisplayName);
    }

    [Fact]
    public void Should_MapChatActionUpdate_When_WebhookPayloadCarriesAction()
    {
        Update update = ParseWebhook("""{"update_id":12,"message":{"message_id":"m12","chat":{"id":"c1"},"from":{"id":"u1"},"action":"typing"}}""");

        Assert.Equal(ContentType.ChatAction, update.ContentType);
    }

    [Fact]
    public void Should_NeverThrow_When_WebhookPayloadIsScalarOrNull()
    {
        Assert.Equal(ContentType.Unknown, ZaloBotClient.ParseWebhookUpdate(JsonElement.Parse("null")).ContentType);
        Assert.Equal(ContentType.Unknown, ZaloBotClient.ParseWebhookUpdate(JsonElement.Parse("\"weird\"")).ContentType);
        Assert.Equal(ContentType.Unknown, ZaloBotClient.ParseWebhookUpdate(JsonElement.Parse("123")).ContentType);
    }

    [Fact]
    public void Should_ParseStringNumericFields_WhenPlatformReturnsStringNumbers()
    {
        Update update = ParseWebhook("""{"update_id":"42","message":{"message_id":"m42","date":"1749632637199","chat":{"id":"c1"},"from":{"id":"u1"},"text":"hi"}}""");

        Assert.Equal(42, update.Id);
        Assert.Equal("m42", update.Message!.MessageId);
        Assert.Equal(1749632637199, update.Message.Date);
    }

    [Fact]
    public void Should_ParseStringBoolFields_WhenPlatformReturnsStringBooleans()
    {
        Update update = ParseWebhook("""{"update_id":7,"message":{"message_id":"m7","chat":{"id":"c1"},"from":{"id":"u1","display_name":"Bot","can_join_groups":"true"},"text":"x"}}""");

        Assert.Equal("Bot", update.FromDisplayName);
    }

    [Fact]
    public void Should_ReturnZeroForUnparsableStringNumbers()
    {
        Update update = ParseWebhook("""{"update_id":"not-a-number","message":{"message_id":"m1","chat":{"id":"c"},"from":{"id":"u"},"text":"x"}}""");

        Assert.Equal(0, update.Id);
    }

    [Theory]
    [InlineData(
        """{"message":{"message_id":"f1","chat":{"id":"c"},"from":{"id":"u"},"file_url":"https://cdn/doc.pdf","caption":"Tài liệu"}}""",
        ContentType.File,
        "Tài liệu")]
    [InlineData(
        """{"message":{"message_id":"f2","chat":{"id":"c"},"from":{"id":"u"},"file_name":"doc.pdf","caption":""}}""",
        ContentType.File,
        "")]
    [InlineData(
        """{"event_name":"message.file.received","message":{"message_id":"f3","chat":{"id":"c"},"from":{"id":"u"},"caption":"Tệp đính kèm"}}""",
        ContentType.File,
        "Tệp đính kèm")]
    [InlineData(
        """{"message":{"message_id":"l1","chat":{"id":"c"},"from":{"id":"u"},"link_url":"https://zalo.me","caption":""}}""",
        ContentType.Link,
        "")]
    [InlineData(
        """{"event_name":"message.link.received","message":{"message_id":"l2","chat":{"id":"c"},"from":{"id":"u"},"caption":"Xem thử"}}""",
        ContentType.Link,
        "Xem thử")]
    public void ParseUpdate_ShouldNotMisclassifyFileOrLinkWithCaptionAsText_WhenMessageTypeOmitted(
        string json, ContentType expectedType, string expectedText)
    {
        Update update = ParseWebhook(json);

        Assert.Equal(expectedType, update.ContentType);
        Assert.NotEqual(ContentType.Text, update.ContentType);
        Assert.Equal(expectedText, update.Text);
    }

    private static Update ParseWebhook(string json)
        => ZaloBotClient.ParseWebhookUpdate(JsonElement.Parse(json));
}
