using Zalo.Bot.Requests;
using Zalo.Bot.UnitTests.Polling;

namespace Zalo.Bot.UnitTests.Serialization;

public class RequestSerializationTests
{
    [Fact]
    public void Should_Serialize_GetUpdatesRequest()
    {
        GetUpdatesRequest request = new() { Offset = 12345, Limit = 50, Timeout = 25 };

        string serialized = JsonSerializer.Serialize(request, JsonBotAPI.Options);
        JsonObject obj = Assert.IsAssignableFrom<JsonObject>(JsonNode.Parse(serialized));

        Assert.Equal(3, obj.Count);
        Assert.Equal(12345L, (long?)obj["offset"]);
        Assert.Equal(50, (int?)obj["limit"]);
        Assert.Equal(25, (int?)obj["timeout"]);
    }

    [Fact]
    public async Task Should_Serialize_SendMessageRequest_With_ParseMode_And_TextStyles()
    {
        SendMessageRequest request = new()
        {
            ChatId = 1_000_000,
            Text = "Hello Zalo",
            ParseMode = "markdown",
            TextStyles = [TextStyle.Of(0, 5, TextStyleCode.Bold, TextStyleCode.ColorRed)],
        };

        using HttpContent content = request.ToHttpContent()!;
        string stringContent = await content.ReadAsStringAsync();
        JsonObject obj = Assert.IsAssignableFrom<JsonObject>(JsonNode.Parse(stringContent));

        Assert.Equal(4, obj.Count);
        Assert.Equal("1000000", (string?)obj["chat_id"]);
        Assert.Equal("Hello Zalo", (string?)obj["text"]);
        Assert.Equal("markdown", (string?)obj["parse_mode"]);
        JsonArray styles = Assert.IsAssignableFrom<JsonArray>(obj["text_styles"]);
        Assert.Single(styles);
        Assert.Equal(0, (int?)styles[0]!["start"]);
        Assert.Equal(5, (int?)styles[0]!["len"]);
    }

    [Fact]
    public async Task Should_Serialize_SendChatActionRequest_With_Enum()
    {
        SendChatActionRequest request = new()
        {
            ChatId = "chat-1",
            Action = ChatAction.UploadPhoto,
        };

        using HttpContent content = request.ToHttpContent()!;
        string stringContent = await content.ReadAsStringAsync();
        JsonObject obj = Assert.IsAssignableFrom<JsonObject>(JsonNode.Parse(stringContent));

        Assert.Equal(2, obj.Count);
        Assert.Equal("chat-1", (string?)obj["chat_id"]);
        Assert.Equal("upload_photo", (string?)obj["action"]);
    }

    [Fact]
    public async Task Should_Build_And_Compare_SendPhotoRequest()
    {
        const string json = """
        {
            "chat_id": "1234567",
            "photo": "https://cdn.pixabay.com/photo/2017/04/11/21/34/giraffe-2222908_640.jpg",
            "caption": "Photo request deserialized from JSON"
        }
        """;
        SendPhotoRequest? request = JsonSerializer.Deserialize<SendPhotoRequest>(json, JsonBotAPI.Options);

        MockZaloBotClient bot = new();
        NotSupportedException ex = await Assert.ThrowsAsync<NotSupportedException>(
            () => bot.SendPhoto(
                1234567,
                "https://cdn.pixabay.com/photo/2017/04/11/21/34/giraffe-2222908_640.jpg",
                caption: "Photo request deserialized from JSON"
            ));
        SendPhotoRequest sentRequest = Assert.IsType<SendPhotoRequest>(ex.Data["request"]);

        Assert.Equal(
            JsonSerializer.Serialize(request, JsonBotAPI.Options),
            JsonSerializer.Serialize(sentRequest, JsonBotAPI.Options));
    }

    [Fact]
    public async Task Should_Build_And_Compare_SendFileRequest()
    {
        const string json = """
        {
            "chat_id": "2345678",
            "file_url": "https://example.com/report.pdf",
            "file_name": "report.pdf",
            "caption": "Q1 report"
        }
        """;
        SendFileRequest request = JsonSerializer.Deserialize<SendFileRequest>(json, JsonBotAPI.Options)!;

        MockZaloBotClient bot = new();
        NotSupportedException ex = await Assert.ThrowsAsync<NotSupportedException>(
            () => bot.SendFile(
                chatId: 2345678,
                file: "https://example.com/report.pdf",
                fileName: "report.pdf",
                caption: "Q1 report"
            ));
        SendFileRequest sentRequest = Assert.IsType<SendFileRequest>(ex.Data["request"]);

        Assert.Equal(
            JsonSerializer.Serialize(request, JsonBotAPI.Options),
            JsonSerializer.Serialize(sentRequest, JsonBotAPI.Options));
    }

    [Fact]
    public async Task Should_Serialize_SendVoiceRequest_And_SetWebhookRequest()
    {
        SendVoiceRequest voiceRequest = new()
        {
            ChatId = "u1",
            Voice = "https://example.com/audio.aac",
        };
        SetWebhookRequest webhookRequest = new()
        {
            Url = "https://app.example.com/hook",
            SecretToken = "my-secret-token-123",
        };

        using HttpContent voiceContent = voiceRequest.ToHttpContent()!;
        using HttpContent webhookContent = webhookRequest.ToHttpContent()!;

        JsonObject voiceJson = Assert.IsAssignableFrom<JsonObject>(JsonNode.Parse(await voiceContent.ReadAsStringAsync()));
        JsonObject webhookJson = Assert.IsAssignableFrom<JsonObject>(JsonNode.Parse(await webhookContent.ReadAsStringAsync()));

        Assert.Equal("https://example.com/audio.aac", (string?)voiceJson["voice_url"]);
        Assert.Equal("https://app.example.com/hook", (string?)webhookJson["url"]);
        Assert.Equal("my-secret-token-123", (string?)webhookJson["secret_token"]);
    }
}
