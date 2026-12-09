using System.Net;
using System.Text;

namespace Zalo.Bot.UnitTests;

public class HttpContentTests : ZaloBotClientTestBase
{
    private const string SendSuccessJson =
        """{"ok":true,"result":{"message_id":"msg-1","date":1749632637199,"message_type":"CHAT_FILE","file_name":"report.pdf","file_size":5,"caption":"cap"}}""";

    [Theory]
    [InlineData(408)]
    [InlineData(403)]
    [InlineData(429)]
    [InlineData(503)]
    public async Task SeekableStreamUpload_ShouldNotDisposeCallerStream_AndShouldResendFullBytesOnRetry(int retryableCode)
    {
        byte[] payload = [10, 20, 30, 40, 50, 60, 70, 80];
        using TrackingStream stream = new(payload, canSeek: true);
        MultipartCaptureHandler handler = new();
        handler.EnqueueJson($$"""{"ok":false,"error_code":{{retryableCode}},"description":"transient"}""");
        handler.EnqueueJson(SendSuccessJson);
        ZaloBotClient client = CreateMultipartClient(handler);

        bool disposedAfterAttempt1 = false;
        handler.AfterAttempt = attemptNumber =>
        {
            if (attemptNumber == 1)
            {
                disposedAfterAttempt1 = stream.IsDisposed;
            }
        };

        Message message = await client.SendFile("123", InputFile.FromStream(stream, "retry.bin", "application/octet-stream"));

        Assert.Equal("msg-1", message.MessageId);
        Assert.False(disposedAfterAttempt1);
        Assert.False(stream.IsDisposed);
        Assert.Equal(2, handler.Attempts.Count);
        Assert.Equal(payload, handler.Attempts[0].GetPart("file").Bytes);
        Assert.Equal(payload, handler.Attempts[1].GetPart("file").Bytes);
    }

    [Fact]
    public async Task SeekableStreamUpload_WithNonZeroInitialPosition_ShouldRewindToInitialPositionOnRetry()
    {
        byte[] fullBuffer = [1, 2, 3, 4, 5, 6, 7, 8];
        byte[] expectedSlice = [4, 5, 6, 7, 8];
        using MemoryStream stream = new(fullBuffer);
        stream.Position = 3;

        MultipartCaptureHandler handler = new();
        handler.EnqueueJson("""{"ok":false,"error_code":408,"description":"timeout"}""");
        handler.EnqueueJson(SendSuccessJson);
        ZaloBotClient client = CreateMultipartClient(handler);

        Message message = await client.SendFile("123", InputFile.FromStream(stream, "slice.bin"));

        Assert.Equal("msg-1", message.MessageId);
        Assert.Equal(2, handler.Attempts.Count);
        Assert.Equal(expectedSlice, handler.Attempts[0].GetPart("file").Bytes);
        Assert.Equal(expectedSlice, handler.Attempts[1].GetPart("file").Bytes);
    }

    [Theory]
    [InlineData(408)]
    [InlineData(429)]
    public async Task NonSeekableStreamUpload_ShouldBufferAndResendFullBytesOnRetry(int retryableCode)
    {
        byte[] payload = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];
        using TrackingStream nonSeekableStream = new(payload, canSeek: false);
        Assert.False(nonSeekableStream.CanSeek);

        MultipartCaptureHandler handler = new();
        handler.EnqueueJson($$"""{"ok":false,"error_code":{{retryableCode}},"description":"transient"}""");
        handler.EnqueueJson(SendSuccessJson);
        ZaloBotClient client = CreateMultipartClient(handler);

        Message message = await client.SendFile("123", InputFile.FromStream(nonSeekableStream, "stream.bin"));

        Assert.Equal("msg-1", message.MessageId);
        Assert.Equal(2, handler.Attempts.Count);
        Assert.Equal(payload, handler.Attempts[0].GetPart("file").Bytes);
        Assert.Equal(payload, handler.Attempts[1].GetPart("file").Bytes);
    }

    [Fact]
    public async Task SendPhoto_And_SendVoice_WithStreams_ShouldBeRetrySafe()
    {
        byte[] photoBytes = [0x89, 0x50, 0x4E, 0x47];
        byte[] voiceBytes = [0xFF, 0xF1, 0x50, 0x80];
        using TrackingStream photoStream = new(photoBytes, canSeek: true);
        using TrackingStream voiceStream = new(voiceBytes, canSeek: false);

        MultipartCaptureHandler handler = new();
        handler.EnqueueJson("""{"ok":false,"error_code":503,"description":"unavailable"}""");
        handler.EnqueueJson("""{"ok":true,"result":{"message_id":"p1","date":1749632637199}}""");
        handler.EnqueueJson("""{"ok":false,"error_code":408,"description":"timeout"}""");
        handler.EnqueueJson("""{"ok":true,"result":{"message_id":"v1","date":1749632637200}}""");
        ZaloBotClient client = CreateMultipartClient(handler);

        Message photoMsg = await client.SendPhoto("123", InputFile.FromStream(photoStream, "pic.png", "image/png"));
        Message voiceMsg = await client.SendVoice("123", InputFile.FromStream(voiceStream, "clip.aac", "audio/aac"));

        Assert.Equal("p1", photoMsg.MessageId);
        Assert.Equal("v1", voiceMsg.MessageId);
        Assert.False(photoStream.IsDisposed);
        Assert.Equal(4, handler.Attempts.Count);
        Assert.Equal(photoBytes, handler.Attempts[0].GetPart("photo").Bytes);
        Assert.Equal(photoBytes, handler.Attempts[1].GetPart("photo").Bytes);
        Assert.Equal(voiceBytes, handler.Attempts[2].GetPart("voice").Bytes);
        Assert.Equal(voiceBytes, handler.Attempts[3].GetPart("voice").Bytes);
    }

    private static ZaloBotClient CreateMultipartClient(HttpMessageHandler handler)
    {
        ZaloBotClientOptions options = new(AccessToken, "http://test.local")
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
            => Parts.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.Ordinal))
                ?? throw new InvalidOperationException($"Missing multipart field '{name}'.");
    }

    private sealed class MultipartCaptureHandler : HttpMessageHandler
    {
        private readonly Queue<string> _responses = new();

        public List<CapturedAttempt> Attempts { get; } = [];

        public Action<int>? AfterAttempt { get; set; }

        public void EnqueueJson(string json) => _responses.Enqueue(json);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string url = request.RequestUri?.ToString() ?? string.Empty;
            string? mediaType = request.Content?.Headers.ContentType?.MediaType;
            List<CapturedPart> parts = [];

            if (request.Content is MultipartFormDataContent multipart)
            {
                foreach (HttpContent part in multipart)
                {
                    string name = part.Headers.ContentDisposition?.Name?.Trim('"') ?? string.Empty;
                    string? fileName = part.Headers.ContentDisposition?.FileName?.Trim('"');
                    string? contentType = part.Headers.ContentType?.ToString();
                    byte[] bytes = await part.ReadAsByteArrayAsync(cancellationToken);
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
