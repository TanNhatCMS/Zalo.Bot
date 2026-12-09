using System.Net.Http.Headers;

namespace Zalo.Bot.Types;

/// <summary>Represents a file to send via URL, file identifier, or <c>multipart/form-data</c> upload.</summary>
[JsonConverter(typeof(InputFileConverter))]
public abstract class InputFile
{
    /// <summary>Type of file to send.</summary>
    public abstract FileType FileType { get; }

    /// <summary>Creates an instance of <see cref="InputFile"/> from a string containing a file's URL or file id.</summary>
    /// <param name="urlOrFileId">A file's URL or a file id.</param>
    /// <returns>An <see cref="InputFileUrl"/> for an absolute URI, or an <see cref="InputFileId"/> otherwise.</returns>
    public static InputFile FromString(string urlOrFileId)
    {
        ArgumentNullException.ThrowIfNull(urlOrFileId);
        return Uri.TryCreate(urlOrFileId, UriKind.Absolute, out var url) ? FromUri(url) : FromFileId(urlOrFileId);
    }

    /// <summary>Creates an <see cref="InputFileStream"/> from a <see cref="Stream"/>.</summary>
    /// <param name="stream">Readable <see cref="Stream"/> with file data to upload. Seekable streams are rewound on retries and never disposed by the SDK.</param>
    /// <param name="fileName">Optional file name. If unspecified, it may be extracted from a <see cref="FileStream"/>.</param>
    /// <param name="contentType">Optional MIME media type (for example <c>"application/pdf"</c>).</param>
    /// <returns>An instance of <see cref="InputFileStream"/>.</returns>
    public static InputFileStream FromStream(Stream stream, string? fileName = default, string? contentType = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        return new(stream, fileName ?? Path.GetFileName((stream as FileStream)?.Name), contentType);
    }

    /// <summary>Creates an <see cref="InputFileStream"/> from a byte array.</summary>
    /// <param name="bytes">File payload bytes.</param>
    /// <param name="fileName">File name reported to the platform.</param>
    /// <param name="contentType">Optional MIME media type.</param>
    /// <returns>An instance of <see cref="InputFileStream"/>.</returns>
    public static InputFileStream FromBytes(byte[] bytes, string fileName, string? contentType = default)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        return new((ReadOnlyMemory<byte>)bytes, fileName, contentType);
    }

    /// <summary>Creates an <see cref="InputFileStream"/> from a read-only byte memory buffer.</summary>
    /// <param name="bytes">File payload bytes.</param>
    /// <param name="fileName">File name reported to the platform.</param>
    /// <param name="contentType">Optional MIME media type.</param>
    /// <returns>An instance of <see cref="InputFileStream"/>.</returns>
    public static InputFileStream FromBytes(ReadOnlyMemory<byte> bytes, string fileName, string? contentType = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        return new(bytes, fileName, contentType);
    }

    /// <summary>Creates an <see cref="InputFileStream"/> from a local file path. The file is read lazily on first send and cached for retries.</summary>
    /// <param name="path">Path to the local file.</param>
    /// <param name="contentType">Optional MIME media type.</param>
    /// <returns>An instance of <see cref="InputFileStream"/>.</returns>
    public static InputFileStream FromFile(string path, string? contentType = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fileName = Path.GetFileName(path);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("File path must contain a non-empty file name.", nameof(path));
        }

        return new(path, fileName, contentType);
    }

    /// <summary>Creates an <see cref="InputFileUrl"/> from a <see cref="Uri"/>.</summary>
    /// <param name="url">A URL of a file.</param>
    /// <returns>An instance of <see cref="InputFileUrl"/>.</returns>
    public static InputFileUrl FromUri(Uri url) => new(url.ThrowIfNull());

    /// <summary>Creates an <see cref="InputFileUrl"/> from a URL passed as a <see cref="string"/>.</summary>
    /// <param name="url">A URL of a file.</param>
    /// <returns>An instance of <see cref="InputFileUrl"/>.</returns>
    public static InputFileUrl FromUri(string url) => new(url.ThrowIfNull());

    /// <summary>Creates an <see cref="InputFileId"/> from a file id.</summary>
    /// <param name="fileId">An ID of a file.</param>
    /// <returns>An instance of <see cref="InputFileId"/>.</returns>
    public static InputFileId FromFileId(string fileId) => new(fileId.ThrowIfNull());

    /// <summary>Implicit operator, same as <see cref="FromStream(Stream, string?, string?)"/>.</summary>
    public static implicit operator InputFile(Stream stream) => FromStream(stream);

    /// <summary>Implicit operator, same as <see cref="FromString(string)"/>, but returns <see langword="null"/> for a <see langword="null"/> string.</summary>
    [return: NotNullIfNotNull(nameof(urlOrFileId))]
    public static implicit operator InputFile?(string? urlOrFileId) => urlOrFileId is null ? null : FromString(urlOrFileId);

    /// <summary>Implicit operator, same as <see cref="FromUri(Uri)"/>.</summary>
    public static implicit operator InputFile(Uri url) => FromUri(url);
}

/// <summary>Represents a file that is already stored on the platform.</summary>
[JsonConverter(typeof(InputFileConverter))]
public class InputFileId : InputFile
{
    /// <inheritdoc/>
    public override FileType FileType => FileType.Id;

    /// <summary>A file identifier.</summary>
    public required string Id { get; set; }

    /// <summary>Initializes a new instance of the <see cref="InputFileId"/> class.</summary>
    public InputFileId() { }

    /// <summary>Initializes a new instance of the <see cref="InputFileId"/> class with a file identifier.</summary>
    /// <param name="id">A file identifier.</param>
    [SetsRequiredMembers]
    public InputFileId(string id) => Id = id.ThrowIfNull();

    /// <summary>Implicit operator, same as <see cref="InputFileId(string)"/>, but returns <see langword="null"/> for a <see langword="null"/> string.</summary>
    [return: NotNullIfNotNull(nameof(fileId))]
    public static implicit operator InputFileId?(string? fileId) => fileId is null ? null : new(fileId);

    /// <inheritdoc/>
    public override string ToString() => Id;
}

/// <summary>Represents the contents of a file to be uploaded via <c>multipart/form-data</c>. Retry-safe across HTTP retries.</summary>
[JsonConverter(typeof(InputFileConverter))]
public class InputFileStream : InputFile
{
    private readonly string? _filePath;
    private Stream? _content;
    private long _initialPosition;
    private byte[]? _cachedBytes;

    /// <inheritdoc/>
    public override FileType FileType => FileType.Stream;

    /// <summary>File content stream to upload when backed by a <see cref="Stream"/>; otherwise <see langword="null"/>.</summary>
    public Stream? Content
    {
        get => _content;
        set
        {
            _content = value;
            _initialPosition = value is not null && value.CanSeek ? value.Position : 0;
        }
    }

    /// <summary>In-memory byte buffer when created via <see cref="InputFile.FromBytes(byte[], string, string?)"/> or
    /// <see cref="InputFile.FromBytes(ReadOnlyMemory{byte}, string, string?)"/>; otherwise <see langword="null"/>.</summary>
    public ReadOnlyMemory<byte>? Bytes { get; }

    /// <summary>Optional file name sent in the <c>multipart/form-data</c> <c>Content-Disposition</c> header.</summary>
    public string? FileName { get; }

    /// <summary>Optional MIME media type (for example <c>"application/pdf"</c>).</summary>
    public string? ContentType { get; }

    /// <summary>Initializes a new instance of the <see cref="InputFileStream"/> class from a <see cref="Stream"/>.</summary>
    /// <param name="content">File content to upload.</param>
    /// <param name="fileName">Optional file name to upload using <c>multipart/form-data</c>.</param>
    /// <param name="contentType">Optional MIME media type.</param>
    public InputFileStream(Stream content, string? fileName = default, string? contentType = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        Content = content;
        FileName = fileName;
        ContentType = contentType;
    }

    /// <summary>Initializes a new instance of the <see cref="InputFileStream"/> class.</summary>
    public InputFileStream() { }

    internal InputFileStream(ReadOnlyMemory<byte> bytes, string fileName, string? contentType)
    {
        Bytes = bytes;
        FileName = fileName;
        ContentType = contentType;
    }

    internal InputFileStream(string filePath, string fileName, string? contentType)
    {
        _filePath = filePath;
        FileName = fileName;
        ContentType = contentType;
    }

    /// <summary>Implicit operator, same as <see cref="InputFileStream(Stream, string?, string?)"/> without a file name.</summary>
    public static implicit operator InputFileStream(Stream stream) => new(stream);

    /// <inheritdoc/>
    public override string ToString()
        => Content is FileStream fs
            ? "stream://" + Path.GetFileName(fs.Name)
            : _filePath is not null
                ? "file://" + Path.GetFileName(_filePath)
                : FileName is not null
                    ? "stream://" + FileName
                    : "stream://0";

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
            throw new InvalidOperationException("InputFileStream has no content source.");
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
            base.Dispose(disposing);
        }
    }
}

/// <summary>Represents an HTTP URL for the file to be sent.</summary>
[JsonConverter(typeof(InputFileConverter))]
public class InputFileUrl : InputFile
{
    /// <inheritdoc/>
    public override FileType FileType => FileType.Url;

    /// <summary>HTTP URL for the file to be sent.</summary>
    public required Uri Url { get; set; }

    /// <summary>Initializes a new instance of the <see cref="InputFileUrl"/> class from a URL string.</summary>
    /// <param name="url">HTTP URL for the file to be sent.</param>
    [SetsRequiredMembers]
    public InputFileUrl(string url) => Url = new(url.ThrowIfNull());

    /// <summary>Initializes a new instance of the <see cref="InputFileUrl"/> class from a <see cref="Uri"/>.</summary>
    /// <param name="uri">HTTP URL for the file to be sent.</param>
    [SetsRequiredMembers]
    public InputFileUrl(Uri uri) => Url = uri.ThrowIfNull();

    /// <summary>Initializes a new instance of the <see cref="InputFileUrl"/> class.</summary>
    public InputFileUrl() { }

    /// <summary>Implicit operator, same as <see cref="InputFileUrl(string)"/>.</summary>
    public static implicit operator InputFileUrl(string url) => new(url);

    /// <summary>Implicit operator, same as <see cref="InputFileUrl(Uri)"/>.</summary>
    public static implicit operator InputFileUrl(Uri uri) => new(uri);

    /// <inheritdoc/>
    public override string ToString() => Url.ToString();
}
