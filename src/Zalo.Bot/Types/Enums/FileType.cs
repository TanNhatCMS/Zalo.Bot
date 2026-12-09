namespace Zalo.Bot.Types.Enums;

/// <summary>Type of an <see cref="InputFile"/>.</summary>
[JsonConverter(typeof(EnumConverter<FileType>))]
public enum FileType
{
    /// <summary>File stream or byte payload uploaded via <c>multipart/form-data</c>.</summary>
    Stream = 1,

    /// <summary>File identifier stored on the platform.</summary>
    Id,

    /// <summary>File HTTP URL.</summary>
    Url,
}
