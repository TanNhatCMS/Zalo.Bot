namespace Zalo.Bot.UnitTests.Serialization;

public class InputFileSerializationTests
{
    [Fact]
    public void Should_Serialize_FileId()
    {
        const string fileId = "This-is-a-file_id";
        InputFileId inputFileId = new(fileId);

        string serializedValue = JsonSerializer.Serialize<InputFile>(inputFileId, JsonBotAPI.Options);

        Assert.Equal($"\"{fileId}\"", serializedValue);
        Assert.Equal(FileType.Id, inputFileId.FileType);
        Assert.Equal(fileId, inputFileId.ToString());
    }

    [Fact]
    public void Should_Serialize_InputUrlFile()
    {
        Uri url = new("https://bot.zapps.me/docs/sample.png");
        InputFileUrl inputFileUrl = new(url);

        string serializedValue = JsonSerializer.Serialize<InputFile>(inputFileUrl, JsonBotAPI.Options);

        Assert.Equal($"\"{url}\"", serializedValue);
        Assert.Equal(FileType.Url, inputFileUrl.FileType);
        Assert.Equal(url.ToString(), inputFileUrl.ToString());
    }

    [Fact]
    public void Should_Deserialize_Url_And_FileId_Strings()
    {
        InputFile? urlFile = JsonSerializer.Deserialize<InputFile>("\"https://example.com/photo.jpg\"", JsonBotAPI.Options);
        InputFile? idFile = JsonSerializer.Deserialize<InputFile>("\"file-id-123\"", JsonBotAPI.Options);
        InputFile? nullFile = JsonSerializer.Deserialize<InputFile>("null", JsonBotAPI.Options);

        InputFileUrl urlResult = Assert.IsType<InputFileUrl>(urlFile);
        Assert.Equal("https://example.com/photo.jpg", urlResult.Url.ToString());

        InputFileId idResult = Assert.IsType<InputFileId>(idFile);
        Assert.Equal("file-id-123", idResult.Id);

        Assert.Null(nullFile);
    }

    [Fact]
    public void Should_Throw_JsonException_When_Deserializing_NonString_InputFile()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<InputFile>("123", JsonBotAPI.Options));
    }

    [Fact]
    public void Should_Throw_NotSupportedException_When_Serializing_InputFileStream()
    {
        using MemoryStream memoryStream = new([1, 2, 3]);
        InputFileStream inputFile = new(memoryStream, "myFile");

        Assert.Equal(FileType.Stream, inputFile.FileType);
        Assert.Throws<NotSupportedException>(() => JsonSerializer.Serialize<InputFile>(inputFile, JsonBotAPI.Options));
    }

    [Fact]
    public void Should_Construct_Variants_Via_Factory_Methods()
    {
        InputFile fromUrlString = InputFile.FromString("https://example.com/a.pdf");
        InputFile fromIdString = InputFile.FromString("abc-123");
        InputFileUrl fromUri = InputFile.FromUri(new Uri("https://example.com/b.pdf"));
        InputFileUrl fromUriString = InputFile.FromUri("https://example.com/c.pdf");
        InputFileId fromFileId = InputFile.FromFileId("id-999");

        Assert.IsType<InputFileUrl>(fromUrlString);
        Assert.Equal("abc-123", Assert.IsType<InputFileId>(fromIdString).Id);
        Assert.Equal("https://example.com/b.pdf", fromUri.Url.ToString());
        Assert.Equal("https://example.com/c.pdf", fromUriString.Url.ToString());
        Assert.Equal("id-999", fromFileId.Id);
    }

    [Fact]
    public void Should_Construct_InputFileStream_From_Stream_Bytes_And_File()
    {
        using MemoryStream ms = new([1, 2, 3]);
        InputFileStream fromStream = InputFile.FromStream(ms, "stream.bin", "application/octet-stream");
        InputFileStream fromBytes = InputFile.FromBytes([4, 5, 6], "bytes.bin", "application/pdf");
        InputFileStream fromMemory = InputFile.FromBytes((ReadOnlyMemory<byte>)new byte[] { 7, 8 }, "mem.bin");
        string localPath = Path.Combine(Path.GetTempPath(), "local.txt");
        InputFileStream fromFile = InputFile.FromFile(localPath, "text/plain");

        Assert.Equal("stream://stream.bin", fromStream.ToString());
        Assert.Equal("stream://bytes.bin", fromBytes.ToString());
        Assert.Equal("stream://mem.bin", fromMemory.ToString());
        Assert.Equal("file://local.txt", fromFile.ToString());
        Assert.Equal("application/pdf", fromBytes.ContentType);
        Assert.Equal("local.txt", fromFile.FileName);
    }

    [Fact]
    public void Should_Support_Implicit_Conversions()
    {
        using MemoryStream stream = new([1, 2]);
        InputFile fromStream = stream;
        InputFile? fromString = "https://example.com/img.png";
        InputFile? fromNullString = (string?)null;
        InputFile fromUri = new Uri("https://example.com/voice.aac");
        InputFileId? idFromString = "stored-id";
        InputFileStream streamFromStream = stream;
        InputFileUrl urlFromString = "https://example.com/file.pdf";
        InputFileUrl urlFromUri = new Uri("https://example.com/file2.pdf");

        Assert.IsType<InputFileStream>(fromStream);
        Assert.IsType<InputFileUrl>(fromString);
        Assert.Null(fromNullString);
        Assert.IsType<InputFileUrl>(fromUri);
        Assert.Equal("stored-id", idFromString?.Id);
        Assert.Same(stream, streamFromStream.Content);
        Assert.Equal("https://example.com/file.pdf", urlFromString.Url.ToString());
        Assert.Equal("https://example.com/file2.pdf", urlFromUri.Url.ToString());
    }
}
