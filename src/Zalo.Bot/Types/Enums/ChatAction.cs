namespace Zalo.Bot.Types.Enums;

/// <summary>Type of action to broadcast in <c>sendChatAction</c> (docs apis/sendChatAction).</summary>
[JsonConverter(typeof(EnumConverter<ChatAction>))]
public enum ChatAction
{
    /// <summary>Bot is typing a text message (<c>"typing"</c>).</summary>
    Typing = 1,

    /// <summary>Bot is uploading a photo (<c>"upload_photo"</c>).</summary>
    UploadPhoto,
}
