using System.Text.Json;
using Shouldly;

namespace Zalo.Bot.UnitTests;

/// <summary>Khoá SDK theo đúng JSON mẫu của tài liệu chính thức cập nhật 22/10/2026:
/// docs/apis/getUpdates.md (result là MỘT object sự kiện) và docs/webhook.md (body không bọc ok/result,
/// có message_type, photo_url, chat_type, is_bot).</summary>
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

    [Test]
    public async Task ShouldReturnOneUpdate_WhenGetUpdatesResultIsSingleEventObject()
    {
        // Arrange — mẫu "Sample response" của docs/apis/getUpdates (22/10/2026)
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":""" + TextEventBody + "}");
        var client = CreateClient(handler);

        // Act
        var updates = await client.GetUpdatesAsync(timeoutSeconds: 30);

        // Assert
        updates.Length.ShouldBe(1);
        var update = updates[0];
        update.EventName.ShouldBe("message.text.received");
        update.ContentType.ShouldBe(ContentType.Text);
        update.Text.ShouldBe("Xin chào");
        update.ChatId.ShouldBe("6ede9afa66b88fe6d6a9");
        update.Message!.MessageId.ShouldBe("2d758cb5e222177a4e35");
        update.Message.Date.ShouldBe(1750316131602);
    }

    [Test]
    public async Task ShouldReturnEmpty_WhenGetUpdatesResultIsEmptyObject()
    {
        // Arrange — long-poll hết hạn không có sự kiện: object rỗng không được thành một update ma
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":{}}""");
        var client = CreateClient(handler);

        // Act
        var updates = await client.GetUpdatesAsync();

        // Assert
        updates.ShouldBeEmpty();
    }

    [Test]
    public void ShouldExposeMessageTypeChatTypeAndIsBot_WhenWebhookBodyFollowsNewDocs()
    {
        // Act — body webhook mới: không bọc ok/result
        var update = Parse(TextEventBody);

        // Assert
        update.MessageType.ShouldBe("CHAT_TEXT");
        update.ChatType.ShouldBe("PRIVATE");
        update.FromIsBot.ShouldBe(false);
        update.FromDisplayName.ShouldBe("Ted");
    }

    [Test]
    public void ShouldParsePhotoUrlAndCaption_WhenWebhookSendsImageEvent()
    {
        // Act
        var update = Parse(ImageEventBody);

        // Assert
        update.EventName.ShouldBe("message.image.received");
        update.MessageType.ShouldBe("CHAT_PHOTO");
        update.ContentType.ShouldBe(ContentType.Photo);
        update.MediaUrl.ShouldBe("https://example.com/photo.jpg");
        update.Text.ShouldBe("Ảnh sản phẩm");
    }

    [Test]
    public void ShouldParsePhotoUrl_WhenImageHasNoCaptionAndNoMessageType()
    {
        // Act
        var update = Parse("""{"event_name":"message.image.received","message":{"message_id":"p1","chat":{"id":"c"},"from":{"id":"u"},"photo_url":"https://example.com/a.jpg"}}""");

        // Assert
        update.ContentType.ShouldBe(ContentType.Photo);
        update.MediaUrl.ShouldBe("https://example.com/a.jpg");
        update.Text.ShouldBeNull();
    }

    [TestCase("CHAT_STICKER", ContentType.Sticker)]
    [TestCase("CHAT_VOICE", ContentType.Voice)]
    [TestCase("CHAT_FILE", ContentType.File)]
    [TestCase("CHAT_LINK", ContentType.Link)]
    public void ShouldClassifyByMessageType_WhenMessageTypePresent(string messageType, ContentType expected)
    {
        // Act
        var update = Parse("""{"message":{"message_id":"x","message_type":"__TYPE__","chat":{"id":"c"},"from":{"id":"u"},"sticker":"cat","url":"https://s/cat.png","voice_url":"https://s/v.mp3"}}"""
            .Replace("__TYPE__", messageType, StringComparison.Ordinal));

        // Assert
        update.ContentType.ShouldBe(expected);
    }

    [Test]
    public void ShouldParseFileReceivedEvent_WhenWebhookSendsChatFile()
    {
        var update = Parse("""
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

        update.EventName.ShouldBe("message.file.received");
        update.MessageType.ShouldBe("CHAT_FILE");
        update.ContentType.ShouldBe(ContentType.File);
        update.FileUrl.ShouldBe("https://files.example.com/bao-cao.pdf");
        update.MediaUrl.ShouldBe("https://files.example.com/bao-cao.pdf");
        update.FileName.ShouldBe("bao-cao.pdf");
        update.FileSize.ShouldBe(284193);
        update.Text.ShouldBe("Báo cáo tháng 8");
    }

    [Test]
    public void ShouldParseLinkReceivedEvent_WhenWebhookSendsChatLinkWithEmptyCaption()
    {
        var update = Parse("""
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

        update.EventName.ShouldBe("message.link.received");
        update.MessageType.ShouldBe("CHAT_LINK");
        update.ContentType.ShouldBe(ContentType.Link);
        update.ChatType.ShouldBe("GROUP");
        update.LinkUrl.ShouldBe("https://bot.zapps.me/docs/webhook/");
        update.Title.ShouldBe("Webhook Docs");
        update.Description.ShouldBe("Official webhook documentation");
        update.ThumbnailUrl.ShouldBe("https://bot.zapps.me/thumb.png");
        update.Text.ShouldBe(string.Empty);
    }

    [Test]
    public void ShouldPreferStickerUrl_AndFallbackToUrl_WhenParsingStickerEvent()
    {
        var withStickerUrl = Parse("""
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

        var withLegacyUrl = Parse("""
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

        withStickerUrl.ContentType.ShouldBe(ContentType.Sticker);
        withStickerUrl.MediaUrl.ShouldBe("https://cdn.example.com/sticker-new.webp");
        withLegacyUrl.ContentType.ShouldBe(ContentType.Sticker);
        withLegacyUrl.MediaUrl.ShouldBe("https://cdn.example.com/sticker-old.png");
    }

    [Test]
    public async Task ShouldParseSendFileResponse_WhenSendFileSucceeds()
    {
        var handler = new FakeHttpMessageHandler();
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
        var client = CreateClient(handler);

        var message = await client.SendFileAsync("abc.xyz", "https://example.com/bao-cao.pdf", caption: "Báo cáo tháng 8");

        message.MessageId.ShouldBe("82599fa32f56d00e8941");
        message.Date.ShouldBe(1749632637199);
        message.MessageType.ShouldBe("CHAT_FILE");
        message.FileName.ShouldBe("bao-cao.pdf");
        message.FileSize.ShouldBe(284193);
        message.Caption.ShouldBe("Báo cáo tháng 8");
    }

    [Test]
    public async Task ShouldParseTestWebhookVerification_IncludingUnreachableOutcome()
    {
        var handler = new FakeHttpMessageHandler();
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
        var client = CreateClient(handler);

        var okResult = await client.TestWebhookAsync();
        var unreachableResult = await client.TestWebhookAsync();

        okResult.Ok.ShouldBe(true);
        okResult.Url.ShouldBe("https://your-webhookurl.com");
        okResult.Outcome.ShouldBe(WebhookOutcome.Ok);
        okResult.Hint.ShouldBe("Your endpoint responded successfully.");

        unreachableResult.Ok.ShouldBe(false);
        unreachableResult.Url.ShouldBe("https://your-webhookurl.com");
        unreachableResult.Outcome.ShouldBe(WebhookOutcome.ErrUnreachable);
        unreachableResult.Hint.ShouldBe("No response received from the webhook URL.");
    }

    [Test]
    public async Task ShouldReturnTrue_WhenDeleteWebhookReturnsEmptyUrlObject()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":{"url":"","updated_at":1749538250568}}""");
        var client = CreateClient(handler);

        var deleted = await client.DeleteWebhookAsync();

        deleted.ShouldBeTrue();
    }

    [Test]
    public async Task ShouldParseUpdatedAt_WhenGetWebhookInfoSucceeds()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"ok":true,"result":{"url":"https://your-webhookurl.com","updated_at":1749633372026}}""");
        var client = CreateClient(handler);

        var info = await client.GetWebhookInfoAsync();

        info.ShouldNotBeNull();
        info.Url.ShouldBe("https://your-webhookurl.com");
        info.UpdatedAt.ShouldBe(1749633372026);
    }

    [Test]
    public void ShouldExposeGroupChatType_WhenChatIsGroup()
    {
        // Act
        var update = Parse("""{"event_name":"message.text.received","message":{"message_id":"g","message_type":"CHAT_TEXT","chat":{"id":"grp","chat_type":"GROUP"},"from":{"id":"u","is_bot":false},"text":"hi"}}""");

        // Assert
        update.ChatType.ShouldBe("GROUP");
        update.ChatId.ShouldBe("grp");
    }

    private static Update Parse(string json) => ZaloBotClient.ParseWebhookUpdate(JsonDocument.Parse(json).RootElement);
}
