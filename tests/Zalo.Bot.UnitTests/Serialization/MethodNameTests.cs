using Zalo.Bot.Requests;

namespace Zalo.Bot.UnitTests.Serialization;

/// <summary>Verifies API method names (case-sensitive per docs/call-api), HTTP verbs,
/// multipart vs JSON content, IsWebhookResponse, and IAuditableRequest.</summary>
public class MethodNameTests
{
    [Fact]
    public void Should_UseDocumentedMethodNames_When_RequestsCreated()
    {
        Assert.Equal("getMe", new GetMeRequest().MethodName);
        Assert.Equal("getUpdates", new GetUpdatesRequest().MethodName);
        Assert.Equal("sendMessage", new SendMessageRequest { ChatId = "1", Text = "hi" }.MethodName);
        Assert.Equal("sendPhoto", new SendPhotoRequest { ChatId = "1", Photo = "https://example.com/u" }.MethodName);
        Assert.Equal("sendSticker", new SendStickerRequest { ChatId = "1", Sticker = "s" }.MethodName);
        Assert.Equal("sendVoice", new SendVoiceRequest { ChatId = "1", Voice = "https://example.com/u" }.MethodName);
        Assert.Equal("sendFile", new SendFileRequest { ChatId = "1", File = "https://example.com/u" }.MethodName);
        Assert.Equal("sendChatAction", new SendChatActionRequest { ChatId = "1", Action = ChatAction.Typing }.MethodName);
        Assert.Equal("setWebhook", new SetWebhookRequest { Url = "https://app.example.com/hook" }.MethodName);
        Assert.Equal("testWebhook", new TestWebhookRequest().MethodName);
        Assert.Equal("deleteWebhook", new DeleteWebhookRequest().MethodName);
        Assert.Equal("getWebhookInfo", new GetWebhookInfoRequest().MethodName);
    }

    [Fact]
    public void Should_UseGetForReadOnlyApis_AndPostForTheRest()
    {
        Assert.Equal(HttpMethod.Get, new GetMeRequest().HttpMethod);
        Assert.Equal(HttpMethod.Get, new GetWebhookInfoRequest().HttpMethod);
        Assert.Null(new GetMeRequest().ToHttpContent());
        Assert.Null(new GetWebhookInfoRequest().ToHttpContent());

        Assert.Equal(HttpMethod.Post, new GetUpdatesRequest().HttpMethod);
        Assert.Equal(HttpMethod.Post, new SendMessageRequest { ChatId = "1", Text = "hi" }.HttpMethod);
        Assert.Equal(HttpMethod.Post, new SendPhotoRequest { ChatId = "1", Photo = "https://example.com/u" }.HttpMethod);
        Assert.Equal(HttpMethod.Post, new SendStickerRequest { ChatId = "1", Sticker = "s" }.HttpMethod);
        Assert.Equal(HttpMethod.Post, new SendVoiceRequest { ChatId = "1", Voice = "https://example.com/u" }.HttpMethod);
        Assert.Equal(HttpMethod.Post, new SendFileRequest { ChatId = "1", File = "https://example.com/u" }.HttpMethod);
        Assert.Equal(HttpMethod.Post, new SendChatActionRequest { ChatId = "1", Action = ChatAction.Typing }.HttpMethod);
        Assert.Equal(HttpMethod.Post, new SetWebhookRequest { Url = "https://app.example.com/hook" }.HttpMethod);
        Assert.Equal(HttpMethod.Post, new TestWebhookRequest().HttpMethod);
        Assert.Equal(HttpMethod.Post, new DeleteWebhookRequest().HttpMethod);
        Assert.Null(new TestWebhookRequest().ToHttpContent());
        Assert.Null(new DeleteWebhookRequest().ToHttpContent());
    }

    [Fact]
    public void Should_BuildMultipartContentForInputFileStream_AndJsonForUrl_OnMediaRequests()
    {
        InputFileStream file = InputFile.FromBytes([1, 2, 3], "sample.bin");

        using HttpContent? photoMultipart = new SendPhotoRequest { ChatId = "1", Photo = file }.ToHttpContent();
        using HttpContent? voiceMultipart = new SendVoiceRequest { ChatId = "1", Voice = file }.ToHttpContent();
        using HttpContent? fileMultipart = new SendFileRequest { ChatId = "1", File = file }.ToHttpContent();

        Assert.IsType<MultipartFormDataContent>(photoMultipart);
        Assert.IsType<MultipartFormDataContent>(voiceMultipart);
        Assert.IsType<MultipartFormDataContent>(fileMultipart);

        using HttpContent? photoJson = new SendPhotoRequest { ChatId = "1", Photo = "https://example.com/p.jpg" }.ToHttpContent();
        using HttpContent? voiceJson = new SendVoiceRequest { ChatId = "1", Voice = "https://example.com/v.aac" }.ToHttpContent();
        using HttpContent? fileJson = new SendFileRequest { ChatId = "1", File = "https://example.com/doc.pdf" }.ToHttpContent();

        Assert.Equal("application/json", photoJson!.Headers.ContentType!.MediaType);
        Assert.Equal("application/json", voiceJson!.Headers.ContentType!.MediaType);
        Assert.Equal("application/json", fileJson!.Headers.ContentType!.MediaType);
    }

    [Fact]
    public void Should_Ignore_IsWebhookResponse_And_MethodName_During_Json_Serialization()
    {
        SendMessageRequest sendMessageRequest = new()
        {
            ChatId = 1,
            Text = "text",
            IsWebhookResponse = true,
        };

        string json = JsonSerializer.Serialize(sendMessageRequest, JsonBotAPI.Options);
        JsonObject obj = Assert.IsAssignableFrom<JsonObject>(JsonNode.Parse(json));

        Assert.True(sendMessageRequest.IsWebhookResponse);
        Assert.Equal(2, obj.Count);
        Assert.Equal("1", (string?)obj["chat_id"]);
        Assert.Equal("text", (string?)obj["text"]);
        Assert.False(obj.ContainsKey("method"));
        Assert.False(obj.ContainsKey("is_webhook_response"));
    }

    [Fact]
    public void Should_Return_Null_AuditJson_For_Parameterless_And_Multipart_Requests()
    {
        InputFileStream file = InputFile.FromBytes([1, 2, 3], "sample.bin");

        IAuditableRequest getMe = new GetMeRequest();
        IAuditableRequest deleteWebhook = new DeleteWebhookRequest();
        IAuditableRequest testWebhook = new TestWebhookRequest();
        IAuditableRequest getWebhookInfo = new GetWebhookInfoRequest();
        IAuditableRequest photoUpload = new SendPhotoRequest { ChatId = "1", Photo = file };
        IAuditableRequest voiceUpload = new SendVoiceRequest { ChatId = "1", Voice = file };
        IAuditableRequest fileUpload = new SendFileRequest { ChatId = "1", File = file };

        Assert.Null(getMe.ToAuditRequestJson());
        Assert.Null(deleteWebhook.ToAuditRequestJson());
        Assert.Null(testWebhook.ToAuditRequestJson());
        Assert.Null(getWebhookInfo.ToAuditRequestJson());
        Assert.Null(photoUpload.ToAuditRequestJson());
        Assert.Null(voiceUpload.ToAuditRequestJson());
        Assert.Null(fileUpload.ToAuditRequestJson());

        IAuditableRequest sendMessage = new SendMessageRequest { ChatId = "1", Text = "hello" };
        IAuditableRequest photoUrl = new SendPhotoRequest { ChatId = "1", Photo = "https://example.com/p.jpg" };
        Assert.Contains("\"text\":\"hello\"", sendMessage.ToAuditRequestJson());
        Assert.Contains("\"photo\":\"https://example.com/p.jpg\"", photoUrl.ToAuditRequestJson());
    }
}
