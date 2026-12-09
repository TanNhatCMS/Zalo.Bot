namespace Zalo.Bot.UnitTests.Serialization;

/// <summary>Validates SDK parsing against official 2026 doc samples:
/// docs/apis/getUpdates.md (single event object result) and docs/webhook.md.</summary>
public class DocsSamples2026Tests : ZaloBotClientTestBase
{
    private const string TextEventBody = """
        {
          "event_name": "message.text.received",
          "message": {
            "message_id": "2d758cb5e222177a4e35",
            "date": 1750316131602,
            "message_type": "CHAT_TEXT",
            "from": { "id": "6ede9afa66b88fe6d6a9", "display_name": "Ted", "is_bot": false },
            "chat": { "id": "6ede9afa66b88fe6d6a9", "chat_type": "PRIVATE" },
            "text": "Xin chào"
          }
        }
        """;

    private const string ImageEventBody = """
        {
          "event_name": "message.image.received",
          "message": {
            "message_id": "2d758cb5e222177a4e36",
            "date": 1750316135240,
            "message_type": "CHAT_PHOTO",
            "from": { "id": "6ede9afa66b88fe6d6a9", "display_name": "Ted", "is_bot": false },
            "chat": { "id": "6ede9afa66b88fe6d6a9", "chat_type": "PRIVATE" },
            "photo_url": "https://example.com/photo.jpg",
            "caption": "Ảnh sản phẩm"
          }
        }
        """;

    [Fact]
    public async Task ShouldReturnOneUpdate_WhenGetUpdatesResultIsSingleEventObject()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson("""{"ok":true,"result":""" + TextEventBody + "}");
        ZaloBotClient client = CreateClient(handler);

        Update[] updates = await client.GetUpdates(timeoutSeconds: 30);

        Assert.Single(updates);
        Update update = updates[0];
        Assert.Equal("message.text.received", update.EventName);
        Assert.Equal(ContentType.Text, update.ContentType);
        Assert.Equal("Xin chào", update.Text);
        Assert.Equal("6ede9afa66b88fe6d6a9", update.ChatId);
        Assert.Equal("2d758cb5e222177a4e35", update.Message!.MessageId);
        Assert.Equal(1750316131602, update.Message.Date);
    }

    [Fact]
    public async Task ShouldReturnEmpty_WhenGetUpdatesResultIsEmptyObject()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson("""{"ok":true,"result":{}}""");
        ZaloBotClient client = CreateClient(handler);

        Update[] updates = await client.GetUpdates();

        Assert.Empty(updates);
    }

    [Fact]
    public void ShouldExposeMessageTypeChatTypeAndIsBot_WhenWebhookBodyFollowsNewDocs()
    {
        Update update = Parse(TextEventBody);

        Assert.Equal("CHAT_TEXT", update.MessageType);
        Assert.Equal("PRIVATE", update.ChatType);
        Assert.False(update.FromIsBot);
        Assert.Equal("Ted", update.FromDisplayName);
    }

    [Fact]
    public void ShouldParsePhotoUrlAndCaption_WhenWebhookSendsImageEvent()
    {
        Update update = Parse(ImageEventBody);

        Assert.Equal("message.image.received", update.EventName);
        Assert.Equal("CHAT_PHOTO", update.MessageType);
        Assert.Equal(ContentType.Photo, update.ContentType);
        Assert.Equal("https://example.com/photo.jpg", update.MediaUrl);
        Assert.Equal("Ảnh sản phẩm", update.Text);
    }

    [Fact]
    public void ShouldParsePhotoUrl_WhenImageHasNoCaptionAndNoMessageType()
    {
        Update update = Parse("""{"event_name":"message.image.received","message":{"message_id":"p1","chat":{"id":"c"},"from":{"id":"u"},"photo_url":"https://example.com/a.jpg"}}""");

        Assert.Equal(ContentType.Photo, update.ContentType);
        Assert.Equal("https://example.com/a.jpg", update.MediaUrl);
        Assert.Null(update.Text);
    }

    [Theory]
    [InlineData("CHAT_STICKER", ContentType.Sticker)]
    [InlineData("CHAT_VOICE", ContentType.Voice)]
    [InlineData("CHAT_FILE", ContentType.File)]
    [InlineData("CHAT_LINK", ContentType.Link)]
    public void ShouldClassifyByMessageType_WhenMessageTypePresent(string messageType, ContentType expected)
    {
        Update update = Parse("""{"message":{"message_id":"x","message_type":"__TYPE__","chat":{"id":"c"},"from":{"id":"u"},"sticker":"cat","url":"https://s/cat.png","voice_url":"https://s/v.mp3"}}"""
            .Replace("__TYPE__", messageType, StringComparison.Ordinal));

        Assert.Equal(expected, update.ContentType);
    }

    [Fact]
    public void ShouldParseFileReceivedEvent_WhenWebhookSendsChatFile()
    {
        Update update = Parse("""
            {
              "event_name": "message.file.received",
              "message": {
                "message_id": "2d758cb5e222177a4e37",
                "date": 1750316140000,
                "message_type": "CHAT_FILE",
                "from": { "id": "6ede9afa66b88fe6d6a9", "display_name": "Ted", "is_bot": false },
                "chat": { "id": "6ede9afa66b88fe6d6a9", "chat_type": "PRIVATE" },
                "file_url": "https://files.example.com/bao-cao.pdf",
                "file_name": "bao-cao.pdf",
                "file_size": 284193,
                "caption": "Báo cáo tháng 8"
              }
            }
            """);

        Assert.Equal("message.file.received", update.EventName);
        Assert.Equal("CHAT_FILE", update.MessageType);
        Assert.Equal(ContentType.File, update.ContentType);
        Assert.Equal("https://files.example.com/bao-cao.pdf", update.FileUrl);
        Assert.Equal("https://files.example.com/bao-cao.pdf", update.MediaUrl);
        Assert.Equal("bao-cao.pdf", update.FileName);
        Assert.Equal(284193, update.FileSize);
        Assert.Equal("Báo cáo tháng 8", update.Text);
    }

    [Fact]
    public void ShouldParseLinkReceivedEvent_WhenWebhookSendsChatLinkWithEmptyCaption()
    {
        Update update = Parse("""
            {
              "event_name": "message.link.received",
              "message": {
                "message_id": "2d758cb5e222177a4e38",
                "date": 1750316145000,
                "message_type": "CHAT_LINK",
                "from": { "id": "6ede9afa66b88fe6d6a9", "display_name": "Ted", "is_bot": false },
                "chat": { "id": "grp-1", "chat_type": "GROUP" },
                "link_url": "https://bot.zapps.me/docs/webhook/",
                "title": "Webhook Docs",
                "description": "Official webhook documentation",
                "thumbnail_url": "https://bot.zapps.me/thumb.png",
                "caption": ""
              }
            }
            """);

        Assert.Equal("message.link.received", update.EventName);
        Assert.Equal("CHAT_LINK", update.MessageType);
        Assert.Equal(ContentType.Link, update.ContentType);
        Assert.Equal("GROUP", update.ChatType);
        Assert.Equal("https://bot.zapps.me/docs/webhook/", update.LinkUrl);
        Assert.Equal("Webhook Docs", update.Title);
        Assert.Equal("Official webhook documentation", update.Description);
        Assert.Equal("https://bot.zapps.me/thumb.png", update.ThumbnailUrl);
        Assert.Equal(string.Empty, update.Text);
    }

    [Fact]
    public void ShouldPreferStickerUrl_AndFallbackToUrl_WhenParsingStickerEvent()
    {
        Update withStickerUrl = Parse("""
            {
              "event_name": "message.sticker.received",
              "message": {
                "message_id": "s1",
                "message_type": "CHAT_STICKER",
                "chat": { "id": "c" },
                "from": { "id": "u" },
                "sticker": "cat-id",
                "sticker_url": "https://cdn.example.com/sticker-new.webp",
                "url": "https://cdn.example.com/sticker-old.png"
              }
            }
            """);

        Update withLegacyUrl = Parse("""
            {
              "event_name": "message.sticker.received",
              "message": {
                "message_id": "s2",
                "message_type": "CHAT_STICKER",
                "chat": { "id": "c" },
                "from": { "id": "u" },
                "sticker": "cat-id",
                "url": "https://cdn.example.com/sticker-old.png"
              }
            }
            """);

        Assert.Equal(ContentType.Sticker, withStickerUrl.ContentType);
        Assert.Equal("https://cdn.example.com/sticker-new.webp", withStickerUrl.MediaUrl);
        Assert.Equal(ContentType.Sticker, withLegacyUrl.ContentType);
        Assert.Equal("https://cdn.example.com/sticker-old.png", withLegacyUrl.MediaUrl);
    }

    [Fact]
    public async Task ShouldParseSendFileResponse_WhenSendFileSucceeds()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson("""
            {
              "ok": true,
              "result": {
                "message_id": "82599fa32f56d00e8941",
                "date": 1749632637199,
                "message_type": "CHAT_FILE",
                "file_name": "bao-cao.pdf",
                "file_size": 284193,
                "caption": "Báo cáo tháng 8"
              }
            }
            """);
        ZaloBotClient client = CreateClient(handler);

        Message message = await client.SendFile("abc.xyz", "https://example.com/bao-cao.pdf", caption: "Báo cáo tháng 8");

        Assert.Equal("82599fa32f56d00e8941", message.MessageId);
        Assert.Equal(1749632637199, message.Date);
        Assert.Equal("CHAT_FILE", message.MessageType);
        Assert.Equal("bao-cao.pdf", message.FileName);
        Assert.Equal(284193, message.FileSize);
        Assert.Equal("Báo cáo tháng 8", message.Caption);
    }

    [Fact]
    public async Task ShouldParseTestWebhookVerification_IncludingUnreachableOutcome()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson("""
            {
              "ok": true,
              "result": {
                "ok": true,
                "url": "https://your-webhookurl.com",
                "outcome": "webhook.ok",
                "hint": "Your endpoint responded successfully."
              }
            }
            """);
        handler.EnqueueJson("""
            {
              "ok": true,
              "result": {
                "ok": false,
                "url": "https://your-webhookurl.com",
                "outcome": "webhook.err.unreachable",
                "hint": "No response received from the webhook URL."
              }
            }
            """);
        ZaloBotClient client = CreateClient(handler);

        WebhookVerification okResult = await client.TestWebhook();
        WebhookVerification unreachableResult = await client.TestWebhook();

        Assert.True(okResult.Ok);
        Assert.Equal("https://your-webhookurl.com", okResult.Url);
        Assert.Equal(WebhookOutcome.Ok, okResult.Outcome);
        Assert.Equal("Your endpoint responded successfully.", okResult.Hint);

        Assert.False(unreachableResult.Ok);
        Assert.Equal("https://your-webhookurl.com", unreachableResult.Url);
        Assert.Equal(WebhookOutcome.ErrUnreachable, unreachableResult.Outcome);
        Assert.Equal("No response received from the webhook URL.", unreachableResult.Hint);
    }

    [Fact]
    public async Task ShouldReturnTrue_WhenDeleteWebhookReturnsEmptyUrlObject()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson("""{"ok":true,"result":{"url":"","updated_at":1749538250568}}""");
        ZaloBotClient client = CreateClient(handler);

        bool deleted = await client.DeleteWebhook();

        Assert.True(deleted);
    }

    [Fact]
    public async Task ShouldParseUpdatedAt_WhenGetWebhookInfoSucceeds()
    {
        FakeHttpMessageHandler handler = new();
        handler.EnqueueJson("""{"ok":true,"result":{"url":"https://your-webhookurl.com","updated_at":1749633372026}}""");
        ZaloBotClient client = CreateClient(handler);

        WebhookInfo? info = await client.GetWebhookInfo();

        Assert.NotNull(info);
        Assert.Equal("https://your-webhookurl.com", info.Url);
        Assert.Equal(1749633372026, info.UpdatedAt);
    }

    [Fact]
    public void ShouldExposeGroupChatType_WhenChatIsGroup()
    {
        Update update = Parse("""{"event_name":"message.text.received","message":{"message_id":"g","message_type":"CHAT_TEXT","chat":{"id":"grp","chat_type":"GROUP"},"from":{"id":"u","is_bot":false},"text":"hi"}}""");

        Assert.Equal("GROUP", update.ChatType);
        Assert.Equal("grp", update.ChatId);
    }

    private static Update Parse(string json) => ZaloBotClient.ParseWebhookUpdate(JsonElement.Parse(json));
}
