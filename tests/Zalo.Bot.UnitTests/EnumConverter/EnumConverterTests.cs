using Zalo.Bot.Serialization;

namespace Zalo.Bot.UnitTests.EnumConverter;

public class EnumConverterTests
{
    public static TheoryData<ChatAction, string> ChatActionTestData => new()
    {
        { ChatAction.Typing, "typing" },
        { ChatAction.UploadPhoto, "upload_photo" },
    };

    public static TheoryData<FileType, string> FileTypeTestData => new()
    {
        { FileType.Stream, "stream" },
        { FileType.Id, "id" },
        { FileType.Url, "url" },
    };

    public static TheoryData<ContentType, string> ContentTypeTestData => new()
    {
        { ContentType.Unknown, "unknown" },
        { ContentType.Text, "text" },
        { ContentType.Photo, "photo" },
        { ContentType.Sticker, "sticker" },
        { ContentType.Voice, "voice" },
        { ContentType.ChatAction, "chat_action" },
        { ContentType.File, "file" },
        { ContentType.Link, "link" },
    };

    [Theory]
    [MemberData(nameof(ChatActionTestData))]
    public void Should_Convert_ChatAction_To_String(ChatAction enumValue, string value)
    {
        ChatActionContainer container = new() { Value = enumValue };
        string expectedResult = @$"{{""value"":""{value}""}}";
        string result = JsonSerializer.Serialize(container, JsonBotAPI.Options);
        Assert.Equal(expectedResult, result);
    }

    [Theory]
    [MemberData(nameof(ChatActionTestData))]
    public void Should_Convert_String_To_ChatAction(ChatAction enumValue, string value)
    {
        string jsonData = @$"{{""value"":""{value}""}}";
        ChatActionContainer? result = JsonSerializer.Deserialize<ChatActionContainer>(jsonData, JsonBotAPI.Options);
        Assert.NotNull(result);
        Assert.Equal(enumValue, result.Value);
    }

    [Theory]
    [MemberData(nameof(FileTypeTestData))]
    public void Should_Convert_FileType_To_String(FileType enumValue, string value)
    {
        FileTypeContainer container = new() { Value = enumValue };
        string expectedResult = @$"{{""value"":""{value}""}}";
        string result = JsonSerializer.Serialize(container, JsonBotAPI.Options);
        Assert.Equal(expectedResult, result);
    }

    [Theory]
    [MemberData(nameof(FileTypeTestData))]
    public void Should_Convert_String_To_FileType(FileType enumValue, string value)
    {
        string jsonData = @$"{{""value"":""{value}""}}";
        FileTypeContainer? result = JsonSerializer.Deserialize<FileTypeContainer>(jsonData, JsonBotAPI.Options);
        Assert.NotNull(result);
        Assert.Equal(enumValue, result.Value);
    }

    [Theory]
    [MemberData(nameof(ContentTypeTestData))]
    public void Should_RoundTrip_ContentType_Via_EnumConverter(ContentType enumValue, string value)
    {
        JsonSerializerOptions options = new(JsonBotAPI.Options)
        {
            Converters = { new EnumConverter<ContentType>() },
        };
        string json = JsonSerializer.Serialize(enumValue, options);
        Assert.Equal($"\"{value}\"", json);

        ContentType back = JsonSerializer.Deserialize<ContentType>(json, options);
        Assert.Equal(enumValue, back);
    }

    [Fact]
    public void Should_Return_Zero_For_Invalid_Value()
    {
        const string jsonData = """{"value":"invalid value"}""";
        ChatActionContainer? result = JsonSerializer.Deserialize<ChatActionContainer>(jsonData, JsonBotAPI.Options);
        Assert.NotNull(result);
        Assert.Equal((ChatAction)0, result.Value);
    }

    [Fact]
    public void Should_Return_Zero_For_Invalid_Numeric_String()
    {
        string jsonData = @$"{{""value"":""{int.MaxValue}""}}";
        ChatActionContainer? result = JsonSerializer.Deserialize<ChatActionContainer>(jsonData, JsonBotAPI.Options);
        Assert.NotNull(result);
        Assert.Equal((ChatAction)0, result.Value);
    }

    [Fact]
    public void Should_Throw_For_Numeric_Value()
    {
        const string jsonData = """{"value":1}""";
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ChatActionContainer>(jsonData, JsonBotAPI.Options));
    }

    [Fact]
    public void Should_Throw_For_Invalid_Serialization_Values()
    {
        ChatActionContainer container = new() { Value = (ChatAction)int.MaxValue };
        Assert.Throws<JsonException>(() => JsonSerializer.Serialize(container, JsonBotAPI.Options));
        container = new() { Value = 0 };
        Assert.Throws<JsonException>(() => JsonSerializer.Serialize(container, JsonBotAPI.Options));
    }

    [Fact]
    public void Should_Return_Zero_For_Supported_Unknown_ContentType()
    {
        JsonSerializerOptions options = new(JsonBotAPI.Options)
        {
            Converters = { new EnumConverter<ContentType>() },
        };
        const string expectedResult = "\"unknown\"";
        Assert.Equal((ContentType)0, ContentType.Unknown);
        string result = JsonSerializer.Serialize((ContentType)0, options);
        Assert.Equal(expectedResult, result);
        ContentType contentType = JsonSerializer.Deserialize<ContentType>(result, options);
        Assert.Equal((ContentType)0, contentType);
    }

    private sealed class ChatActionContainer
    {
        [JsonRequired]
        public ChatAction? Value { get; init; }
    }

    private sealed class FileTypeContainer
    {
        [JsonRequired]
        public FileType? Value { get; init; }
    }
}
