using System.Net.Http.Headers;

namespace Zalo.Bot.Types;

/// <summary>Represents a file to be uploaded via <c>multipart/form-data</c> (for example in
/// <c>sendPhoto</c>, <c>sendVoice</c>, or <c>sendFile</c>). Retry-safe across HTTP retries.</summary>
public sealed class InputFile
{
    private readonly long _initialPosition;
    private readonly string? _filePath;
    private byte[]? _cachedBytes;

    private InputFile(Stream? content, ReadOnlyMemory<byte>? bytes, string? filePath, string fileName, string? contentType)
    {
        Content = content;
        Bytes = bytes;
        _filePath = filePath;
        FileName = fileName;
        ContentType = contentType;
        if (content is not null && content.CanSeek)
        {
            _initialPosition = content.Position;
        }
    }

    /// <summary>Source stream when created via <see cref="FromStream"/>; otherwise <see langword="null"/>.</summary>
    public Stream? Content { get; }

    /// <summary>In-memory byte buffer when created via <see cref="FromBytes(byte[], string, string?)"/> or
    /// <see cref="FromBytes(ReadOnlyMemory{byte}, string, string?)"/>; otherwise <see langword="null"/>.</summary>
    public ReadOnlyMemory<byte>? Bytes { get; }

    /// <summary>File name sent in the <c>multipart/form-data</c> <c>Content-Disposition</c> header.</summary>
    public string FileName { get; }

    /// <summary>Optional MIME media type (for example <c>"application/pdf"</c>).</summary>
    public string? ContentType { get; }

    /// <summary>Creates an <see cref="InputFile"/> backed by a <see cref="Stream"/>.</summary>
    /// <param name="content">Readable stream containing the file payload. Seekable streams are rewound on retries and never disposed by the SDK.</param>
    /// <param name="fileName">File name reported to the platform.</param>
    /// <param name="contentType">Optional MIME media type.</param>
    public static InputFile FromStream(Stream content, string fileName, string? contentType = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        return new InputFile(content, null, null, fileName, contentType);
    }

    /// <summary>Creates an <see cref="InputFile"/> from a byte array.</summary>
    /// <param name="bytes">File payload bytes.</param>
    /// <param name="fileName">File name reported to the platform.</param>
    /// <param name="contentType">Optional MIME media type.</param>
    public static InputFile FromBytes(byte[] bytes, string fileName, string? contentType = default)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        return new InputFile(null, bytes, null, fileName, contentType);
    }

    /// <summary>Creates an <see cref="InputFile"/> from a read-only byte memory buffer.</summary>
    /// <param name="bytes">File payload bytes.</param>
    /// <param name="fileName">File name reported to the platform.</param>
    /// <param name="contentType">Optional MIME media type.</param>
    public static InputFile FromBytes(ReadOnlyMemory<byte> bytes, string fileName, string? contentType = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        return new InputFile(null, bytes, null, fileName, contentType);
    }

    /// <summary>Creates an <see cref="InputFile"/> from a local file path. The file is read lazily on first send and cached for retries.</summary>
    /// <param name="path">Path to the local file.</param>
    /// <param name="contentType">Optional MIME media type.</param>
    public static InputFile FromFile(string path, string? contentType = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fileName = Path.GetFileName(path);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("File path must contain a non-empty file name.", nameof(path));
        }

        return new InputFile(null, null, path, fileName, contentType);
    }

    internal HttpContent CreateHttpContent()
    {
        HttpContent httpContent;

        if (_cachedBytes is not null)
        {
            httpContent = new ByteArrayContent(_cachedBytes);
        }
        else if (Bytes is { } memory)
        {
            _cachedBytes = memory.ToArray();
            httpContent = new ByteArrayContent(_cachedBytes);
        }
        else if (_filePath is not null)
        {
            _cachedBytes = File.ReadAllBytes(_filePath);
            httpContent = new ByteArrayContent(_cachedBytes);
        }
        else if (Content is not null)
        {
            if (Content.CanSeek)
            {
                Content.Position = _initialPosition;
                httpContent = new StreamContent(new NonDisposingStream(Content));
            }
            else
            {
                // Buffer non-seekable streams once so 403/408/429/503 retries can resend the payload.
                using var buffer = new MemoryStream();
                Content.CopyTo(buffer);
                _cachedBytes = buffer.ToArray();
                httpContent = new ByteArrayContent(_cachedBytes);
            }
        }
        else
        {
            throw new InvalidOperationException("InputFile has no content source.");
        }

        if (!string.IsNullOrWhiteSpace(ContentType))
        {
            httpContent.Headers.ContentType = MediaTypeHeaderValue.Parse(ContentType);
        }

        return httpContent;
    }

    private sealed class NonDisposingStream(Stream inner) : Stream
    {
        public override bool CanRead => inner.CanRead;
        public override bool CanSeek => inner.CanSeek;
        public override bool CanWrite => inner.CanWrite;
        public override bool CanTimeout => inner.CanTimeout;
        public override long Length => inner.Length;

        public override long Position
        {
            get => inner.Position;
            set => inner.Position = value;
        }

        public override int ReadTimeout
        {
            get => inner.ReadTimeout;
            set => inner.ReadTimeout = value;
        }

        public override int WriteTimeout
        {
            get => inner.WriteTimeout;
            set => inner.WriteTimeout = value;
        }

        public override void Flush() => inner.Flush();
        public override Task FlushAsync(CancellationToken cancellationToken) => inner.FlushAsync(cancellationToken);
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
        public override int Read(Span<byte> buffer) => inner.Read(buffer);
        public override int ReadByte() => inner.ReadByte();
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            => inner.ReadAsync(buffer, offset, count, cancellationToken);
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            => inner.ReadAsync(buffer, cancellationToken);
        public override void CopyTo(Stream destination, int bufferSize) => inner.CopyTo(destination, bufferSize);
        public override Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken)
            => inner.CopyToAsync(destination, bufferSize, cancellationToken);
        public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);
        public override void SetLength(long value) => inner.SetLength(value);
        public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);
        public override void Write(ReadOnlySpan<byte> buffer) => inner.Write(buffer);
        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            => inner.WriteAsync(buffer, offset, count, cancellationToken);
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
            => inner.WriteAsync(buffer, cancellationToken);

        protected override void Dispose(bool disposing)
        {
            // Intentionally do not dispose the caller's stream so MultipartFormDataContent disposal preserves retries.
        }
    }
}
