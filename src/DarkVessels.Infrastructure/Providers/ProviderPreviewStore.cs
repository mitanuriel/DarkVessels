using System.Buffers;
using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;

namespace DarkVessels.Infrastructure.Providers;

public interface IProviderPreviewStore
{
    Task<StoredProviderPreview?> StoreAsync(
        Stream content,
        ProviderPreviewStorageRequest request,
        CancellationToken cancellationToken = default);

    Task<ProviderPreviewContent?> ReadAsync(
        string? previewReference,
        long maximumBytes,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        string? previewReference,
        CancellationToken cancellationToken = default);

    Task<PreviewTemporaryFileCleanupResult> CleanupTemporaryFilesAsync(
        DateTimeOffset staleBeforeUtc,
        CancellationToken cancellationToken = default);
}

public sealed class ProviderPreviewStorageRequest
{
    private const int MaximumDimensionPixels = 1024;
    private const long MaximumSizeBytes = 2 * 1024 * 1024;

    public ProviderPreviewStorageRequest(
        string contentType,
        int expectedWidth,
        int expectedHeight,
        long maximumBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(expectedWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(expectedHeight);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumBytes);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(expectedWidth, MaximumDimensionPixels);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(expectedHeight, MaximumDimensionPixels);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maximumBytes, MaximumSizeBytes);

        ContentType = contentType;
        ExpectedWidth = expectedWidth;
        ExpectedHeight = expectedHeight;
        MaximumBytes = maximumBytes;
    }

    public string ContentType { get; }

    public int ExpectedWidth { get; }

    public int ExpectedHeight { get; }

    public long MaximumBytes { get; }
}

public sealed record StoredProviderPreview(
    string PreviewReference,
    string ContentType,
    long ByteCount,
    int Width,
    int Height);

public sealed record ProviderPreviewContent(
    string ContentType,
    byte[] Content,
    int Width,
    int Height);

/// <summary>
/// Safe aggregate counts from a preview-store staging-file sweep. It exposes
/// no file name, path, exception, preview reference, or content.
/// </summary>
public sealed record PreviewTemporaryFileCleanupResult(
    int EligibleFileCount,
    int DeletedFileCount,
    int FailedFileCount);

/// <summary>
/// Stores bounded PNG previews under server-generated names and exposes only
/// opaque references. The configured storage root never crosses this boundary.
/// </summary>
public sealed class FileSystemProviderPreviewStore : IProviderPreviewStore
{
    private const string PngContentType = "image/png";
    private const string ReferencePrefix = "preview://v1/";
    private const string ReferenceSuffix = ".png";
    private const string TemporaryFilePrefix = ".preview-";
    private const string TemporaryFileSuffix = ".tmp";
    private const int TokenLength = 64;
    private const int MaximumPublishAttempts = 8;
    private const int MaximumReadDimensionPixels = 1024;
    private const long MaximumReadSizeBytes = 2 * 1024 * 1024;
    private const UnixFileMode PrivateRootMode =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    private const UnixFileMode PrivateFileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] IhdrType = "IHDR"u8.ToArray();
    private static readonly byte[] IdatType = "IDAT"u8.ToArray();
    private static readonly byte[] IendType = "IEND"u8.ToArray();

    private readonly string _rootPath;

    public FileSystemProviderPreviewStore(string rootPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);

        _rootPath = Path.GetFullPath(rootPath);
        Directory.CreateDirectory(_rootPath);
        if (IsReparsePoint(_rootPath))
        {
            throw new ArgumentException(
                "The preview storage root cannot be a reparse point.",
                nameof(rootPath));
        }

        HardenUnixPermissions(_rootPath, PrivateRootMode);
    }

    public async Task<StoredProviderPreview?> StoreAsync(
        Stream content,
        ProviderPreviewStorageRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(request);
        if (!content.CanRead)
        {
            throw new ArgumentException("The preview content stream must be readable.", nameof(content));
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (!string.Equals(request.ContentType, PngContentType, StringComparison.Ordinal))
        {
            return null;
        }

        EnsureStorageRoot();
        var temporaryPath = Path.Combine(_rootPath, $".preview-{Guid.NewGuid():N}.tmp");
        var published = false;

        try
        {
            byte[] canonicalBytes;
            int width;
            int height;
            var fileOptions = new FileStreamOptions
            {
                Mode = FileMode.CreateNew,
                Access = FileAccess.ReadWrite,
                Share = FileShare.None,
                BufferSize = 81920,
                Options = FileOptions.Asynchronous | FileOptions.WriteThrough
            };
            if (!OperatingSystem.IsWindows())
            {
                fileOptions.UnixCreateMode = PrivateFileMode;
            }

            await using (var output = new FileStream(
                temporaryPath,
                fileOptions))
            {
                var buffer = ArrayPool<byte>.Shared.Rent(81920);
                try
                {
                    long totalBytes = 0;
                    while (true)
                    {
                        var read = await content.ReadAsync(
                            buffer.AsMemory(0, buffer.Length),
                            cancellationToken);
                        if (read == 0)
                        {
                            break;
                        }

                        if (read > request.MaximumBytes - totalBytes)
                        {
                            return null;
                        }

                        await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                        totalBytes += read;
                    }

                    await output.FlushAsync(cancellationToken);
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(buffer);
                }

                output.Position = 0;
                var inputBytes = await ReadBoundedAsync(output, request.MaximumBytes, cancellationToken);
                if (inputBytes is null ||
                    !TryCanonicalizePng(
                        inputBytes,
                        request.ExpectedWidth,
                        request.ExpectedHeight,
                        out canonicalBytes,
                        out width,
                        out height) ||
                    width != request.ExpectedWidth ||
                    height != request.ExpectedHeight ||
                    canonicalBytes.LongLength > request.MaximumBytes)
                {
                    return null;
                }

                output.Position = 0;
                output.SetLength(0);
                await output.WriteAsync(canonicalBytes, cancellationToken);
                await output.FlushAsync(cancellationToken);
            }

            if (canonicalBytes.Length == 0)
            {
                return null;
            }

            cancellationToken.ThrowIfCancellationRequested();
            for (var attempt = 0; attempt < MaximumPublishAttempts; attempt++)
            {
                var token = CreateToken();
                var publishedPath = Path.Combine(_rootPath, $"{token}.png");
                try
                {
                    File.Move(temporaryPath, publishedPath, overwrite: false);
                    published = true;
                    return new StoredProviderPreview(
                        $"{ReferencePrefix}{token}{ReferenceSuffix}",
                        PngContentType,
                        canonicalBytes.LongLength,
                        width,
                        height);
                }
                catch (IOException) when (File.Exists(publishedPath))
                {
                    // A cryptographically random collision is improbable, but
                    // retry without replacing an existing preview if it occurs.
                }
            }

            throw new IOException("A unique opaque preview reference could not be generated.");
        }
        finally
        {
            if (!published && File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    public async Task<ProviderPreviewContent?> ReadAsync(
        string? previewReference,
        long maximumBytes,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumBytes);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maximumBytes, MaximumReadSizeBytes);
        cancellationToken.ThrowIfCancellationRequested();

        if (!TryParseReference(previewReference, out var token))
        {
            return null;
        }

        EnsureStorageRoot();
        var publishedPath = Path.Combine(_rootPath, $"{token}.png");
        try
        {
            if (IsReparsePoint(publishedPath))
            {
                return null;
            }

            await using var input = new FileStream(
                publishedPath,
                new FileStreamOptions
                {
                    Mode = FileMode.Open,
                    Access = FileAccess.Read,
                    Share = FileShare.Read,
                    BufferSize = 81920,
                    Options = FileOptions.Asynchronous | FileOptions.SequentialScan
                });
            if (IsReparsePoint(publishedPath))
            {
                return null;
            }

            var bytes = await ReadBoundedAsync(input, maximumBytes, cancellationToken);
            if (bytes is null ||
                !TryCanonicalizePng(
                    bytes,
                    MaximumReadDimensionPixels,
                    MaximumReadDimensionPixels,
                    out var canonicalBytes,
                    out var width,
                    out var height) ||
                canonicalBytes.LongLength > maximumBytes)
            {
                return null;
            }

            return new ProviderPreviewContent(PngContentType, canonicalBytes, width, height);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
    }

    public Task<bool> DeleteAsync(
        string? previewReference,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryParseReference(previewReference, out var token))
        {
            return Task.FromResult(false);
        }

        EnsureStorageRoot();
        var publishedPath = Path.Combine(_rootPath, $"{token}.png");
        try
        {
            if (!File.Exists(publishedPath) || IsReparsePoint(publishedPath))
            {
                return Task.FromResult(false);
            }

            File.Delete(publishedPath);
            return Task.FromResult(true);
        }
        catch (FileNotFoundException)
        {
            return Task.FromResult(false);
        }
        catch (DirectoryNotFoundException)
        {
            return Task.FromResult(false);
        }
    }

    /// <summary>
    /// Removes only exact, stale, private staging names created by this store.
    /// Published opaque previews are intentionally outside the retention
    /// boundary so successful result references remain available.
    /// </summary>
    public Task<PreviewTemporaryFileCleanupResult> CleanupTemporaryFilesAsync(
        DateTimeOffset staleBeforeUtc,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureStorageRoot();

        var eligibleFileCount = 0;
        var deletedFileCount = 0;
        var failedFileCount = 0;
        var staleBefore = staleBeforeUtc.UtcDateTime;
        foreach (var candidatePath in Directory.EnumerateFileSystemEntries(_rootPath))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                if (!IsOwnedTemporaryFileName(Path.GetFileName(candidatePath)))
                {
                    continue;
                }

                var attributes = File.GetAttributes(candidatePath);
                if (attributes.HasFlag(FileAttributes.Directory) ||
                    attributes.HasFlag(FileAttributes.ReparsePoint) ||
                    File.GetLastWriteTimeUtc(candidatePath) > staleBefore)
                {
                    continue;
                }

                eligibleFileCount++;
                if (IsReparsePoint(candidatePath))
                {
                    continue;
                }

                File.Delete(candidatePath);
                deletedFileCount++;
            }
            catch (FileNotFoundException)
            {
                // A concurrent completion or cleanup made this candidate safe.
            }
            catch (DirectoryNotFoundException)
            {
                // The storage root is revalidated before every sweep.
                throw;
            }
            catch (IOException)
            {
                failedFileCount++;
            }
            catch (UnauthorizedAccessException)
            {
                failedFileCount++;
            }
        }

        return Task.FromResult(new PreviewTemporaryFileCleanupResult(
            eligibleFileCount,
            deletedFileCount,
            failedFileCount));
    }

    private void EnsureStorageRoot()
    {
        Directory.CreateDirectory(_rootPath);
        var attributes = File.GetAttributes(_rootPath);
        if (!attributes.HasFlag(FileAttributes.Directory) ||
            attributes.HasFlag(FileAttributes.ReparsePoint))
        {
            throw new IOException("The preview storage root is not a safe directory.");
        }


        HardenUnixPermissions(_rootPath, PrivateRootMode);
    }

    private static void HardenUnixPermissions(string path, UnixFileMode mode)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, mode);
        }
    }

    private static async Task<byte[]?> ReadBoundedAsync(
        Stream input,
        long maximumBytes,
        CancellationToken cancellationToken)
    {
        using var output = new MemoryStream(capacity: (int)Math.Min(maximumBytes, 81920));
        var buffer = ArrayPool<byte>.Shared.Rent(81920);
        try
        {
            long totalBytes = 0;
            while (true)
            {
                var remainingWithSentinel = maximumBytes - totalBytes + 1;
                var requestedBytes = (int)Math.Min(buffer.Length, remainingWithSentinel);
                var read = await input.ReadAsync(
                    buffer.AsMemory(0, requestedBytes),
                    cancellationToken);
                if (read == 0)
                {
                    return output.ToArray();
                }

                if (read > maximumBytes - totalBytes)
                {
                    return null;
                }

                await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                totalBytes += read;
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static bool TryCanonicalizePng(
        byte[] content,
        int maximumWidth,
        int maximumHeight,
        out byte[] canonicalContent,
        out int width,
        out int height)
    {
        canonicalContent = [];
        width = 0;
        height = 0;
        if (content.Length < PngSignature.Length + 25 + 12 ||
            !content.AsSpan(0, PngSignature.Length).SequenceEqual(PngSignature))
        {
            return false;
        }

        try
        {
            var offset = PngSignature.Length;
            var seenHeader = false;
            var seenImageData = false;
            var imageDataClosed = false;
            using var imageData = new MemoryStream();

            while (offset < content.Length)
            {
                if (content.Length - offset < 12)
                {
                    return false;
                }

                var chunkLengthValue = BinaryPrimitives.ReadUInt32BigEndian(content.AsSpan(offset, 4));
                if (chunkLengthValue > int.MaxValue)
                {
                    return false;
                }

                var chunkLength = checked((int)chunkLengthValue);
                var chunkEnd = checked(offset + 12 + chunkLength);
                if (chunkEnd > content.Length)
                {
                    return false;
                }

                var chunkType = content.AsSpan(offset + 4, 4);
                var chunkData = content.AsSpan(offset + 8, chunkLength);
                var storedCrc = BinaryPrimitives.ReadUInt32BigEndian(
                    content.AsSpan(offset + 8 + chunkLength, 4));
                if (!IsValidChunkType(chunkType) ||
                    CalculateCrc32(chunkType, chunkData) != storedCrc)
                {
                    return false;
                }

                if (!seenHeader)
                {
                    if (!chunkType.SequenceEqual(IhdrType) ||
                        chunkLength != 13 ||
                        !TryReadHeader(
                            chunkData,
                            maximumWidth,
                            maximumHeight,
                            out width,
                            out height))
                    {
                        return false;
                    }

                    seenHeader = true;
                }
                else if (chunkType.SequenceEqual(IdatType))
                {
                    if (imageDataClosed)
                    {
                        return false;
                    }

                    imageData.Write(chunkData);
                    seenImageData = true;
                }
                else if (chunkType.SequenceEqual(IendType))
                {
                    if (chunkLength != 0 ||
                        !seenImageData ||
                        chunkEnd != content.Length ||
                        !TryDecodeRgbaPayload(
                            imageData.ToArray(),
                            width,
                            height,
                            out var scanlines))
                    {
                        return false;
                    }

                    canonicalContent = CreateCanonicalPng(width, height, scanlines);
                    return true;
                }
                else
                {
                    if (IsCriticalChunk(chunkType))
                    {
                        return false;
                    }

                    imageDataClosed |= seenImageData;
                }

                offset = chunkEnd;
            }

            return false;
        }
        catch (InvalidDataException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
        catch (OverflowException)
        {
            return false;
        }
    }

    private static bool TryReadHeader(
        ReadOnlySpan<byte> header,
        int maximumWidth,
        int maximumHeight,
        out int width,
        out int height)
    {
        width = 0;
        height = 0;
        var parsedWidth = BinaryPrimitives.ReadUInt32BigEndian(header[..4]);
        var parsedHeight = BinaryPrimitives.ReadUInt32BigEndian(header.Slice(4, 4));
        if (parsedWidth == 0 ||
            parsedHeight == 0 ||
            parsedWidth > maximumWidth ||
            parsedHeight > maximumHeight ||
            header[8] != 8 ||
            header[9] != 6 ||
            header[10] != 0 ||
            header[11] != 0 ||
            header[12] != 0)
        {
            return false;
        }

        width = checked((int)parsedWidth);
        height = checked((int)parsedHeight);
        return true;
    }

    private static bool TryDecodeRgbaPayload(
        byte[] imageData,
        int width,
        int height,
        out byte[] scanlines)
    {
        scanlines = [];
        if (imageData.Length == 0)
        {
            return false;
        }

        var scanlineLength = checked((width * 4) + 1);
        scanlines = new byte[checked(scanlineLength * height)];
        using var input = new MemoryStream(imageData, writable: false);
        using var decompressed = new ZLibStream(input, CompressionMode.Decompress, leaveOpen: false);
        for (var row = 0; row < height; row++)
        {
            var scanline = scanlines.AsSpan(row * scanlineLength, scanlineLength);
            var offset = 0;
            while (offset < scanline.Length)
            {
                var read = decompressed.Read(scanline[offset..]);
                if (read == 0)
                {
                    return false;
                }

                offset += read;
            }

            if (scanline[0] > 4)
            {
                return false;
            }
        }

        return decompressed.ReadByte() == -1;
    }

    private static byte[] CreateCanonicalPng(int width, int height, byte[] scanlines)
    {
        using var imageData = new MemoryStream();
        using (var compressor = new ZLibStream(
            imageData,
            CompressionLevel.SmallestSize,
            leaveOpen: true))
        {
            compressor.Write(scanlines);
        }

        using var output = new MemoryStream();
        output.Write(PngSignature);
        var header = new byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(0, 4), checked((uint)width));
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(4, 4), checked((uint)height));
        header[8] = 8;
        header[9] = 6;
        WriteChunk(output, IhdrType, header);
        WriteChunk(output, IdatType, imageData.ToArray());
        WriteChunk(output, IendType, []);
        return output.ToArray();
    }

    private static void WriteChunk(
        Stream output,
        ReadOnlySpan<byte> chunkType,
        ReadOnlySpan<byte> chunkData)
    {
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(length, checked((uint)chunkData.Length));
        output.Write(length);
        output.Write(chunkType);
        output.Write(chunkData);

        Span<byte> crc = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crc, CalculateCrc32(chunkType, chunkData));
        output.Write(crc);
    }

    private static bool IsValidChunkType(ReadOnlySpan<byte> chunkType)
    {
        foreach (var character in chunkType)
        {
            if (character is not (>= (byte)'A' and <= (byte)'Z') and
                not (>= (byte)'a' and <= (byte)'z'))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsCriticalChunk(ReadOnlySpan<byte> chunkType) =>
        chunkType[0] is >= (byte)'A' and <= (byte)'Z';

    private static uint CalculateCrc32(ReadOnlySpan<byte> chunkType, ReadOnlySpan<byte> chunkData)
    {
        var crc = uint.MaxValue;
        crc = UpdateCrc32(crc, chunkType);
        crc = UpdateCrc32(crc, chunkData);
        return ~crc;
    }

    private static uint UpdateCrc32(uint crc, ReadOnlySpan<byte> content)
    {
        foreach (var value in content)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) == 1
                    ? (crc >> 1) ^ 0xEDB88320u
                    : crc >> 1;
            }
        }

        return crc;
    }

    private static bool TryParseReference(string? previewReference, out string token)
    {
        token = string.Empty;
        if (previewReference is null ||
            previewReference.Length != ReferencePrefix.Length + TokenLength + ReferenceSuffix.Length ||
            !previewReference.StartsWith(ReferencePrefix, StringComparison.Ordinal) ||
            !previewReference.EndsWith(ReferenceSuffix, StringComparison.Ordinal))
        {
            return false;
        }

        var candidate = previewReference.AsSpan(
            ReferencePrefix.Length,
            TokenLength);
        foreach (var character in candidate)
        {
            if (!char.IsAsciiDigit(character) && character is not (>= 'a' and <= 'f'))
            {
                return false;
            }
        }

        token = candidate.ToString();
        return true;
    }

    private static bool IsOwnedTemporaryFileName(string fileName)
    {
        const int temporaryTokenLength = 32;
        if (fileName.Length != TemporaryFilePrefix.Length + temporaryTokenLength + TemporaryFileSuffix.Length ||
            !fileName.StartsWith(TemporaryFilePrefix, StringComparison.Ordinal) ||
            !fileName.EndsWith(TemporaryFileSuffix, StringComparison.Ordinal))
        {
            return false;
        }

        var token = fileName.AsSpan(TemporaryFilePrefix.Length, temporaryTokenLength);
        foreach (var character in token)
        {
            if (!char.IsAsciiDigit(character) && character is not (>= 'a' and <= 'f'))
            {
                return false;
            }
        }

        return true;
    }

    private static string CreateToken() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

    private static bool IsReparsePoint(string path) =>
        File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint);
}
