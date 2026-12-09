using System.Net;
using System.Text;
using Zalo.Bot.Requests;

namespace Zalo.Bot.UnitTests;

public class MultipartUploadTests : ZaloBotClientTestBase
{
    private const string SendSuccessJson =
        """{"ok":true,"result":{"message_id":"msg-1","date":1749632637199,"message_type":"CHAT_FILE","file_name":"report.pdf","file_size":5,"caption":"cap"}}""";

    [Test]
    public async Task SendFileAsync_WithUrl_ShouldSendJsonAndPopulateRequestJson()
    {
        var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(SendSuccessJson);
        var client = CreateClient(handler);

        var message = await client.SendFileAsync(
            "123",
            "https://example.com/report.pdf",
            fileName: "q1-report.pdf",
            caption: "Q1 report");

        handler.RequestUrls[0].ShouldBe($"{BotUrl}/sendFile");
        handler.Requests[0].Content!.Headers.ContentType!.MediaType.ShouldBe("application/json");
        handler.RequestBodies[0].ShouldContain("\"chat_id\":\"123\"");
        handler.RequestBodies[0].ShouldContain("\"file_url\":\"https://example.com/report.pdf\"");
        handler.RequestBodies[0].ShouldContain("\"file_name\":\"q1-report.pdf\"");
        handler.RequestBodies[0].ShouldContain("\"caption\":\"Q1 report\"");
        message.RequestJson.ShouldNotBeNull();
        message.RequestJson.ShouldContain("\"file_url\":\"https://example.com/report.pdf\"");
    }

    [Test]
    public async Task SendFileAsync_WithBytes_ShouldSendMultipartWithExpectedFieldsAndNullRequestJson()
    {
        var payload = new byte[] { 0x25, 0x50, 0x44, 0x46, 0x00, 0xFF };
        var handler = new MultipartCaptureHandler();
        handler.EnqueueJson(SendSuccessJson);
        var client = CreateClient(handler);

        var message = await client.SendFileAsync(
            "chat-42",
            InputFile.FromBytes(payload, "report.pdf", "application/pdf"),
            fileName: "display.pdf",
            caption: "Monthly report");

        handler.Attempts.Count.ShouldBe(1);
        var attempt = handler.Attempts[0];
        attempt.Url.ShouldBe($"{BotUrl}/sendFile");
        attempt.MediaType.ShouldBe("multipart/form-data");
        attempt.GetText("chat_id").ShouldBe("chat-42");
        attempt.GetText("file_name").ShouldBe("display.pdf");
        attempt.GetText("caption").ShouldBe("Monthly report");

        var filePart = attempt.GetPart("file");
        filePart.FileName.ShouldBe("report.pdf");
        filePart.ContentType.ShouldBe("application/pdf");
        filePart.Bytes.ShouldBe(payload);
        message.RequestJson.ShouldBeNull();
    }

    [Test]
    public async Task SendFileAsync_WithStream_ShouldSendMultipartAndOmitOptionalFieldsWhenNull()
    {
        var payload = Encoding.UTF8.GetBytes("hello file stream");
        using var stream = new TrackingStream(payload);
        var handler = new MultipartCaptureHandler();
        handler.EnqueueJson(SendSuccessJson);
        var client = CreateClient(handler);

        var message = await client.SendFileAsync("123", InputFile.FromStream(stream, "notes.txt", "text/plain"));

        var attempt = handler.Attempts[0];
        attempt.MediaType.ShouldBe("multipart/form-data");
        attempt.GetText("chat_id").ShouldBe("123");
        attempt.TryGetPart("file_name").ShouldBeNull();
        attempt.TryGetPart("caption").ShouldBeNull();

        var filePart = attempt.GetPart("file");
        filePart.FileName.ShouldBe("notes.txt");
        filePart.ContentType.ShouldBe("text/plain");
        filePart.Bytes.ShouldBe(payload);
        message.RequestJson.ShouldBeNull();
        stream.IsDisposed.ShouldBeFalse();
    }

    [Test]
    public async Task SendFileAsync_WithTempFile_ShouldUploadFileBytesAndNullRequestJson()
    {
        var payload = new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x14, 0x00 };
        var tempPath = Path.Combine(Path.GetTempPath(), $"zalobot-{Guid.NewGuid():N}.zip");
        await File.WriteAllBytesAsync(tempPath, payload);

        try
        {
            var handler = new MultipartCaptureHandler();
            handler.EnqueueJson(SendSuccessJson);
            var client = CreateClient(handler);

            var message = await client.SendFileAsync("123", InputFile.FromFile(tempPath, "application/zip"));

            var attempt = handler.Attempts[0];
            attempt.Url.ShouldBe($"{BotUrl}/sendFile");
            attempt.MediaType.ShouldBe("multipart/form-data");
            attempt.GetText("chat_id").ShouldBe("123");

            var filePart = attempt.GetPart("file");
            filePart.FileName.ShouldBe(Path.GetFileName(tempPath));
            filePart.ContentType.ShouldBe("application/zip");
            filePart.Bytes.ShouldBe(payload);
            message.RequestJson.ShouldBeNull();
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    [Test]
    public async Task SendPhotoAsync_WithInputFile_ShouldUsePhotoFieldAndNullRequestJson_WhileUrlPopulatesRequestJson()
    {
        var payload = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        var handler = new MultipartCaptureHandler();
        handler.EnqueueJson("""{"ok":true,"result":{"message_id":"p1","date":1749632637199}}""");
        handler.EnqueueJson("""{"ok":true,"result":{"message_id":"p2","date":1749632637200}}""");
        var client = CreateClient(handler);

        var uploadMessage = await client.SendPhotoAsync(
            "123",
            InputFile.FromBytes(payload, "photo.png", "image/png"),
            caption: "Product shot");
        var urlMessage = await client.SendPhotoAsync("123", "https://example.com/photo.png");

        var uploadAttempt = handler.Attempts[0];
        uploadAttempt.Url.ShouldBe($"{BotUrl}/sendPhoto");
        uploadAttempt.MediaType.ShouldBe("multipart/form-data");
        uploadAttempt.GetText("chat_id").ShouldBe("123");
        uploadAttempt.GetText("caption").ShouldBe("Product shot");
        var photoPart = uploadAttempt.GetPart("photo");
        photoPart.FileName.ShouldBe("photo.png");
        photoPart.ContentType.ShouldBe("image/png");
        photoPart.Bytes.ShouldBe(payload);
        uploadMessage.RequestJson.ShouldBeNull();

        handler.Attempts[1].MediaType.ShouldBe("application/json");
        urlMessage.RequestJson.ShouldNotBeNull();
        urlMessage.RequestJson.ShouldContain("\"photo\":\"https://example.com/photo.png\"");
    }

    [Test]
    public async Task SendVoiceAsync_WithInputFile_ShouldUseVoiceFieldAndNullRequestJson_WhileUrlPopulatesRequestJson()
    {
        var payload = new byte[] { 0xFF, 0xF1, 0x50, 0x80, 0x02, 0x1F, 0xFC };
        var handler = new MultipartCaptureHandler();
        handler.EnqueueJson("""{"ok":true,"result":{"message_id":"v1","date":1749632637199}}""");
        handler.EnqueueJson("""{"ok":true,"result":{"message_id":"v2","date":1749632637200}}""");
        var client = CreateClient(handler);

        var uploadMessage = await client.SendVoiceAsync(
            "123",
            InputFile.FromBytes(payload, "clip.aac", "audio/aac"));
        var urlMessage = await client.SendVoiceAsync("123", "https://example.com/clip.aac");

        var uploadAttempt = handler.Attempts[0];
        uploadAttempt.Url.ShouldBe($"{BotUrl}/sendVoice");
        uploadAttempt.MediaType.ShouldBe("multipart/form-data");
        uploadAttempt.GetText("chat_id").ShouldBe("123");
        var voicePart = uploadAttempt.GetPart("voice");
        voicePart.FileName.ShouldBe("clip.aac");
        voicePart.ContentType.ShouldBe("audio/aac");
        voicePart.Bytes.ShouldBe(payload);
        uploadMessage.RequestJson.ShouldBeNull();

        handler.Attempts[1].MediaType.ShouldBe("application/json");
        urlMessage.RequestJson.ShouldNotBeNull();
        urlMessage.RequestJson.ShouldContain("\"voice_url\":\"https://example.com/clip.aac\"");
    }

    [Test]
    public void MediaRequests_ShouldThrowArgumentException_WhenBothUrlAndFileOrNeitherProvided()
    {
        var file = InputFile.FromBytes([1, 2, 3], "sample.bin");

        Should.Throw<ArgumentException>(() => new SendPhotoRequest { ChatId = "1" }.ToHttpContent());
        Should.Throw<ArgumentException>(() => new SendPhotoRequest { ChatId = "1", Photo = "https://a/p.jpg", PhotoFile = file }.ToHttpContent());

        Should.Throw<ArgumentException>(() => new SendVoiceRequest { ChatId = "1" }.ToHttpContent());
        Should.Throw<ArgumentException>(() => new SendVoiceRequest { ChatId = "1", VoiceUrl = "https://a/v.aac", Voice = file }.ToHttpContent());

        Should.Throw<ArgumentException>(() => new SendFileRequest { ChatId = "1" }.ToHttpContent());
        Should.Throw<ArgumentException>(() => new SendFileRequest { ChatId = "1", FileUrl = "https://a/f.pdf", File = file }.ToHttpContent());
    }

    [Test]
    public void SendFileAsync_ShouldValidateFileNameAndCaptionLengthsLocally()
    {
        var handler = new FakeHttpMessageHandler();
        var client = CreateClient(handler);
        var file = InputFile.FromBytes([1, 2, 3], "doc.pdf");
        var longFileName = new string('f', 256);
        var longCaption = new string('c', 2001);

        var urlFileNameEx = Should.Throw<ArgumentException>(() =>
            client.SendFileAsync("123", "https://example.com/doc.pdf", fileName: longFileName));
        var uploadFileNameEx = Should.Throw<ArgumentException>(() =>
            client.SendFileAsync("123", file, fileName: longFileName));
        var urlCaptionEx = Should.Throw<ArgumentException>(() =>
            client.SendFileAsync("123", "https://example.com/doc.pdf", caption: longCaption));
        var uploadCaptionEx = Should.Throw<ArgumentException>(() =>
            client.SendFileAsync("123", file, caption: longCaption));

        urlFileNameEx.ParamName.ShouldBe("fileName");
        uploadFileNameEx.ParamName.ShouldBe("fileName");
        urlCaptionEx.ParamName.ShouldBe("caption");
        uploadCaptionEx.ParamName.ShouldBe("caption");
        handler.RequestCount.ShouldBe(0);
    }

    [TestCase(408)]
    [TestCase(403)]
    [TestCase(503)]
    public async Task SeekableStreamUpload_ShouldNotDisposeCallerStreamAndShouldResendFullBytesOnRetry(int retryableCode)
    {
        var payload = new byte[] { 10, 20, 30, 40, 50, 60, 70, 80 };
        using var stream = new TrackingStream(payload, canSeek: true);
        var handler = new MultipartCaptureHandler();
        handler.EnqueueJson($$"""{"ok":false,"error_code":{{retryableCode}},"description":"transient"}""");
        handler.EnqueueJson(SendSuccessJson);
        var client = CreateClient(handler);

        var disposedAfterAttempt1 = false;
        handler.AfterAttempt = attemptNumber =>
        {
            if (attemptNumber == 1)
            {
                disposedAfterAttempt1 = stream.IsDisposed;
            }
        };

        var message = await client.SendFileAsync("123", InputFile.FromStream(stream, "retry.bin", "application/octet-stream"));

        message.MessageId.ShouldBe("msg-1");
        disposedAfterAttempt1.ShouldBeFalse();
        stream.IsDisposed.ShouldBeFalse();
        handler.Attempts.Count.ShouldBe(2);
        handler.Attempts[0].GetPart("file").Bytes.ShouldBe(payload);
        handler.Attempts[1].GetPart("file").Bytes.ShouldBe(payload);
    }

    [Test]
    public async Task NonSeekableStreamUpload_ShouldBufferAndResendFullBytesOn408Retry()
    {
        var payload = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        using var nonSeekableStream = new TrackingStream(payload, canSeek: false);
        nonSeekableStream.CanSeek.ShouldBeFalse();

        var handler = new MultipartCaptureHandler();
        handler.EnqueueJson("""{"ok":false,"error_code":408,"description":"timeout"}""");
        handler.EnqueueJson(SendSuccessJson);
        var client = CreateClient(handler);

        var message = await client.SendFileAsync("123", InputFile.FromStream(nonSeekableStream, "stream.bin"));

        message.MessageId.ShouldBe("msg-1");
        handler.Attempts.Count.ShouldBe(2);
        handler.Attempts[0].GetPart("file").Bytes.ShouldBe(payload);
        handler.Attempts[1].GetPart("file").Bytes.ShouldBe(payload);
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

    private sealed class TrackingStream(byte[] data, bool canSeek = true) : Stream
    {
        private readonly MemoryStream _inner = new(data);

        public bool IsDisposed { get; private set; }

        public override bool CanRead => !IsDisposed && _inner.CanRead;
        public override bool CanSeek => !IsDisposed && canSeek;
        public override bool CanWrite => false;
        public override long Length => _inner.Length;

        public override long Position
        {
            get => _inner.Position;
            set
            {
                if (!canSeek)
                {
                    throw new NotSupportedException();
                }

                _inner.Position = value;
            }
        }

        public override void Flush() => _inner.Flush();
        public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);
        public override int Read(Span<byte> buffer) => _inner.Read(buffer);
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            => _inner.ReadAsync(buffer, offset, count, cancellationToken);
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            => _inner.ReadAsync(buffer, cancellationToken);

        public override long Seek(long offset, SeekOrigin origin)
            => canSeek ? _inner.Seek(offset, origin) : throw new NotSupportedException();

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
            => TryGetPart(name) ?? throw new AssertionException($"Missing multipart field '{name}'.");

        public CapturedPart? TryGetPart(string name)
            => Parts.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.Ordinal));

        public string GetText(string name)
            => Encoding.UTF8.GetString(GetPart(name).Bytes);
    }

    private sealed class MultipartCaptureHandler : HttpMessageHandler
    {
        private readonly Queue<string> _responses = new();

        public List<CapturedAttempt> Attempts { get; } = [];

        public Action<int>? AfterAttempt { get; set; }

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
            AfterAttempt?.Invoke(Attempts.Count);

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
