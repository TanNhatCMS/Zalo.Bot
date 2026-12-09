using System.Net;
using System.Text;
using Zalo.Bot.Requests;

namespace Zalo.Bot.UnitTests.Requests;

public class MultipartUploadTests : ZaloBotClientTestBase
{
    private const string SendSuccessJson =
        """{"ok":true,"result":{"message_id":"msg-1","date":1749632637199,"message_type":"CHAT_FILE","file_name":"report.pdf","file_size":5,"caption":"cap"}}""";

    private static readonly byte[] SampleValidationBytes = [1, 2, 3];

    [Fact]
    public async Task SendFile_WithUrl_ShouldSendJsonAndPopulateRequestJson()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(SendSuccessJson);
        var client = CreateClient(handler);

        var message = await client.SendFile(
            "123",
            "https://example.com/report.pdf",
            fileName: "q1-report.pdf",
            caption: "Q1 report");

        Assert.Equal($"{BotUrl}/sendFile", handler.RequestUrls[0]);
        Assert.Equal("application/json", handler.Requests[0].Content!.Headers.ContentType!.MediaType);
        Assert.Contains("\"chat_id\":\"123\"", handler.RequestBodies[0]);
        Assert.Contains("\"file_url\":\"https://example.com/report.pdf\"", handler.RequestBodies[0]);
        Assert.Contains("\"file_name\":\"q1-report.pdf\"", handler.RequestBodies[0]);
        Assert.Contains("\"caption\":\"Q1 report\"", handler.RequestBodies[0]);
        Assert.NotNull(message.RequestJson);
        Assert.Contains("\"file_url\":\"https://example.com/report.pdf\"", message.RequestJson);
    }

    [Fact]
    public async Task SendFile_WithBytes_ShouldSendMultipartWithExpectedFieldsAndNullRequestJson()
    {
        byte[] payload = [0x25, 0x50, 0x44, 0x46, 0x00, 0xFF];
        var handler = new MultipartCaptureHandler();
        handler.EnqueueJson(SendSuccessJson);
        var client = CreateClient(handler);

        var message = await client.SendFile(
            "chat-42",
            InputFile.FromBytes(payload, "report.pdf", "application/pdf"),
            fileName: "display.pdf",
            caption: "Monthly report");

        var attempt = Assert.Single(handler.Attempts);
        Assert.Equal($"{BotUrl}/sendFile", attempt.Url);
        Assert.Equal("multipart/form-data", attempt.MediaType);
        Assert.Equal("chat-42", attempt.GetText("chat_id"));
        Assert.Equal("display.pdf", attempt.GetText("file_name"));
        Assert.Equal("Monthly report", attempt.GetText("caption"));

        var filePart = attempt.GetPart("file");
        Assert.Equal("report.pdf", filePart.FileName);
        Assert.Equal("application/pdf", filePart.ContentType);
        Assert.Equal(payload, filePart.Bytes);
        Assert.Null(message.RequestJson);
    }

    [Fact]
    public async Task SendFile_WithStream_ShouldSendMultipartAndOmitOptionalFieldsWhenNull()
    {
        var payload = Encoding.UTF8.GetBytes("hello file stream");
        using var stream = new TrackingStream(payload);
        var handler = new MultipartCaptureHandler();
        handler.EnqueueJson(SendSuccessJson);
        var client = CreateClient(handler);

        var message = await client.SendFile("123", InputFile.FromStream(stream, "notes.txt", "text/plain"));

        var attempt = handler.Attempts[0];
        Assert.Equal("multipart/form-data", attempt.MediaType);
        Assert.Equal("123", attempt.GetText("chat_id"));
        Assert.Null(attempt.TryGetPart("file_name"));
        Assert.Null(attempt.TryGetPart("caption"));

        var filePart = attempt.GetPart("file");
        Assert.Equal("notes.txt", filePart.FileName);
        Assert.Equal("text/plain", filePart.ContentType);
        Assert.Equal(payload, filePart.Bytes);
        Assert.Null(message.RequestJson);
        Assert.False(stream.IsDisposed);
    }

    [Fact]
    public async Task SendFile_WithTempFile_ShouldUploadFileBytesAndNullRequestJson()
    {
        byte[] payload = [0x50, 0x4B, 0x03, 0x04, 0x14, 0x00];
        var tempPath = Path.Combine(Path.GetTempPath(), $"zalobot-{Guid.NewGuid():N}.zip");
        await File.WriteAllBytesAsync(tempPath, payload);

        try
        {
            var handler = new MultipartCaptureHandler();
            handler.EnqueueJson(SendSuccessJson);
            var client = CreateClient(handler);

            var message = await client.SendFile("123", InputFile.FromFile(tempPath, "application/zip"));

            var attempt = handler.Attempts[0];
            Assert.Equal($"{BotUrl}/sendFile", attempt.Url);
            Assert.Equal("multipart/form-data", attempt.MediaType);
            Assert.Equal("123", attempt.GetText("chat_id"));

            var filePart = attempt.GetPart("file");
            Assert.Equal(Path.GetFileName(tempPath), filePart.FileName);
            Assert.Equal("application/zip", filePart.ContentType);
            Assert.Equal(payload, filePart.Bytes);
            Assert.Null(message.RequestJson);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    [Fact]
    public async Task SendPhoto_WithInputFile_ShouldUsePhotoFieldAndNullRequestJson_WhileUrlPopulatesRequestJson()
    {
        byte[] payload = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        var handler = new MultipartCaptureHandler();
        handler.EnqueueJson("""{"ok":true,"result":{"message_id":"p1","date":1749632637199}}""");
        handler.EnqueueJson("""{"ok":true,"result":{"message_id":"p2","date":1749632637200}}""");
        var client = CreateClient(handler);

        var uploadMessage = await client.SendPhoto(
            "123",
            InputFile.FromBytes(payload, "photo.png", "image/png"),
            caption: "Product shot");
        var urlMessage = await client.SendPhoto("123", "https://example.com/photo.png");

        var uploadAttempt = handler.Attempts[0];
        Assert.Equal($"{BotUrl}/sendPhoto", uploadAttempt.Url);
        Assert.Equal("multipart/form-data", uploadAttempt.MediaType);
        Assert.Equal("123", uploadAttempt.GetText("chat_id"));
        Assert.Equal("Product shot", uploadAttempt.GetText("caption"));
        var photoPart = uploadAttempt.GetPart("photo");
        Assert.Equal("photo.png", photoPart.FileName);
        Assert.Equal("image/png", photoPart.ContentType);
        Assert.Equal(payload, photoPart.Bytes);
        Assert.Null(uploadMessage.RequestJson);

        Assert.Equal("application/json", handler.Attempts[1].MediaType);
        Assert.NotNull(urlMessage.RequestJson);
        Assert.Contains("\"photo\":\"https://example.com/photo.png\"", urlMessage.RequestJson);
    }

    [Fact]
    public async Task SendVoice_WithInputFile_ShouldUseVoiceFieldAndNullRequestJson_WhileUrlPopulatesRequestJson()
    {
        byte[] payload = [0xFF, 0xF1, 0x50, 0x80, 0x02, 0x1F, 0xFC];
        var handler = new MultipartCaptureHandler();
        handler.EnqueueJson("""{"ok":true,"result":{"message_id":"v1","date":1749632637199}}""");
        handler.EnqueueJson("""{"ok":true,"result":{"message_id":"v2","date":1749632637200}}""");
        var client = CreateClient(handler);

        var uploadMessage = await client.SendVoice(
            "123",
            InputFile.FromBytes(payload, "clip.aac", "audio/aac"));
        var urlMessage = await client.SendVoice("123", "https://example.com/clip.aac");

        var uploadAttempt = handler.Attempts[0];
        Assert.Equal($"{BotUrl}/sendVoice", uploadAttempt.Url);
        Assert.Equal("multipart/form-data", uploadAttempt.MediaType);
        Assert.Equal("123", uploadAttempt.GetText("chat_id"));
        var voicePart = uploadAttempt.GetPart("voice");
        Assert.Equal("clip.aac", voicePart.FileName);
        Assert.Equal("audio/aac", voicePart.ContentType);
        Assert.Equal(payload, voicePart.Bytes);
        Assert.Null(uploadMessage.RequestJson);

        Assert.Equal("application/json", handler.Attempts[1].MediaType);
        Assert.NotNull(urlMessage.RequestJson);
        Assert.Contains("\"voice_url\":\"https://example.com/clip.aac\"", urlMessage.RequestJson);
    }

    [Fact]
    public async Task MediaRequests_ShouldThrowArgumentException_WhenFileIsNullOrHasEmptyFileId()
    {
        var handler = new FakeHttpMessageHandler();
        var client = CreateClient(handler);

        Assert.Throws<ArgumentNullException>(() => new SendPhotoRequest { ChatId = "1", Photo = null! }.ToHttpContent());
        Assert.Throws<ArgumentException>(() => new SendPhotoRequest { ChatId = "1", Photo = InputFile.FromFileId(" ") }.ToHttpContent());

        Assert.Throws<ArgumentNullException>(() => new SendVoiceRequest { ChatId = "1", Voice = null! }.ToHttpContent());
        Assert.Throws<ArgumentException>(() => new SendVoiceRequest { ChatId = "1", Voice = InputFile.FromFileId("") }.ToHttpContent());

        Assert.Throws<ArgumentNullException>(() => new SendFileRequest { ChatId = "1", File = null! }.ToHttpContent());
        Assert.Throws<ArgumentException>(() => new SendFileRequest { ChatId = "1", File = InputFile.FromFileId("   ") }.ToHttpContent());

        await Assert.ThrowsAsync<ArgumentNullException>(() => client.SendPhoto("1", null!));
        await Assert.ThrowsAsync<ArgumentException>(() => client.SendPhoto("1", InputFile.FromFileId(string.Empty)));
        await Assert.ThrowsAsync<ArgumentNullException>(() => client.SendVoice("1", null!));
        await Assert.ThrowsAsync<ArgumentException>(() => client.SendVoice("1", InputFile.FromFileId(" ")));
        await Assert.ThrowsAsync<ArgumentNullException>(() => client.SendFile("1", null!));
        await Assert.ThrowsAsync<ArgumentException>(() => client.SendFile("1", InputFile.FromFileId(string.Empty)));

        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task SendFile_ShouldValidateFileNameAndCaptionLengthsLocally()
    {
        var handler = new FakeHttpMessageHandler();
        var client = CreateClient(handler);
        var file = InputFile.FromBytes(SampleValidationBytes, "doc.pdf");
        var longFileName = new string('f', 256);
        var longCaption = new string('c', 2001);

        var urlFileNameEx = await Assert.ThrowsAsync<ArgumentException>(() =>
            client.SendFile("123", "https://example.com/doc.pdf", fileName: longFileName));
        var uploadFileNameEx = await Assert.ThrowsAsync<ArgumentException>(() =>
            client.SendFile("123", file, fileName: longFileName));
        var urlCaptionEx = await Assert.ThrowsAsync<ArgumentException>(() =>
            client.SendFile("123", "https://example.com/doc.pdf", caption: longCaption));
        var uploadCaptionEx = await Assert.ThrowsAsync<ArgumentException>(() =>
            client.SendFile("123", file, caption: longCaption));

        Assert.Equal("fileName", urlFileNameEx.ParamName);
        Assert.Equal("fileName", uploadFileNameEx.ParamName);
        Assert.Equal("caption", urlCaptionEx.ParamName);
        Assert.Equal("caption", uploadCaptionEx.ParamName);
        Assert.Equal(0, handler.RequestCount);
    }

    private static ZaloBotClient CreateClient(HttpMessageHandler handler)
    {
        var options = new ZaloBotClientOptions(AccessToken, "http://test.local")
        {
            RetryMaxAttempts = 3,
            RetryBaseBackoffSeconds = 0,
            RetryBackoffMultiplier = 2.0,
        };
        return new ZaloBotClient(options, new HttpClient(handler));
    }

    private sealed class TrackingStream(byte[] data) : Stream
    {
        private readonly MemoryStream _inner = new(data);

        public bool IsDisposed { get; private set; }

        public override bool CanRead => !IsDisposed && _inner.CanRead;
        public override bool CanSeek => !IsDisposed && _inner.CanSeek;
        public override bool CanWrite => false;
        public override long Length => _inner.Length;

        public override long Position
        {
            get => _inner.Position;
            set => _inner.Position = value;
        }

        public override void Flush() => _inner.Flush();
        public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);
        public override int Read(Span<byte> buffer) => _inner.Read(buffer);
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            => _inner.ReadAsync(buffer, offset, count, cancellationToken);
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            => _inner.ReadAsync(buffer, cancellationToken);
        public override long Seek(long offset, SeekOrigin origin) => _inner.Seek(offset, origin);
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            IsDisposed = true;
            if (disposing)
            {
                _inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }

    private sealed record CapturedPart(string Name, string? FileName, string? ContentType, byte[] Bytes);

    private sealed record CapturedAttempt(string Url, string? MediaType, IReadOnlyList<CapturedPart> Parts)
    {
        public CapturedPart GetPart(string name)
            => TryGetPart(name) ?? throw new InvalidOperationException($"Missing multipart field '{name}'.");

        public CapturedPart? TryGetPart(string name)
            => Parts.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.Ordinal));

        public string GetText(string name)
            => Encoding.UTF8.GetString(GetPart(name).Bytes);
    }

    private sealed class MultipartCaptureHandler : HttpMessageHandler
    {
        private readonly Queue<string> _responses = new();

        public List<CapturedAttempt> Attempts { get; } = [];

        public void EnqueueJson(string json) => _responses.Enqueue(json);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri?.ToString() ?? string.Empty;
            var mediaType = request.Content?.Headers.ContentType?.MediaType;
            var parts = new List<CapturedPart>();

            if (request.Content is MultipartFormDataContent multipart)
            {
                foreach (var part in multipart)
                {
                    var name = part.Headers.ContentDisposition?.Name?.Trim('"') ?? string.Empty;
                    var fileName = part.Headers.ContentDisposition?.FileName?.Trim('"');
                    var contentType = part.Headers.ContentType?.ToString();
                    var bytes = await part.ReadAsByteArrayAsync(cancellationToken);
                    parts.Add(new CapturedPart(name, fileName, contentType, bytes));
                }
            }

            Attempts.Add(new CapturedAttempt(url, mediaType, parts));

            if (_responses.Count == 0)
            {
                throw new InvalidOperationException("MultipartCaptureHandler has no queued response left.");
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_responses.Dequeue(), Encoding.UTF8, "application/json"),
            };
        }
    }
}
