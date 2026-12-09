using Zalo.Bot.Requests;

namespace Zalo.Bot;

/// <summary>JsonSerializerContext for Zalo Bot API serialization with source generation.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault)]
[JsonSerializable(typeof(GetMeRequest))]
[JsonSerializable(typeof(GetUpdatesRequest))]
[JsonSerializable(typeof(SendMessageRequest))]
[JsonSerializable(typeof(SendPhotoRequest))]
[JsonSerializable(typeof(SendStickerRequest))]
[JsonSerializable(typeof(SendVoiceRequest))]
[JsonSerializable(typeof(SendFileRequest))]
[JsonSerializable(typeof(SendChatActionRequest))]
[JsonSerializable(typeof(SetWebhookRequest))]
[JsonSerializable(typeof(TestWebhookRequest))]
[JsonSerializable(typeof(DeleteWebhookRequest))]
[JsonSerializable(typeof(GetWebhookInfoRequest))]
[JsonSerializable(typeof(ApiResponse<JsonElement>))]
[JsonSerializable(typeof(ApiResponse))]
[JsonSerializable(typeof(User))]
[JsonSerializable(typeof(Message))]
[JsonSerializable(typeof(Update))]
[JsonSerializable(typeof(WebhookInfo))]
[JsonSerializable(typeof(SetWebhookResult))]
[JsonSerializable(typeof(WebhookVerification))]
[JsonSerializable(typeof(TextStyle))]
[JsonSerializable(typeof(ChatId))]
[JsonSerializable(typeof(ChatAction))]
[JsonSerializable(typeof(ContentType))]
[JsonSerializable(typeof(FileType))]
public partial class JsonBotSerializerContext : JsonSerializerContext;
