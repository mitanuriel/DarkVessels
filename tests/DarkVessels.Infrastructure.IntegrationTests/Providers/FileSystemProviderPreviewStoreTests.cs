using System.Buffers.Binary;
using System.IO.Compression;
using DarkVessels.Infrastructure.Providers;

namespace DarkVessels.Infrastructure.IntegrationTests.Providers;

public sealed class FileSystemProviderPreviewStoreTests : IDisposable
{
    private readonly string _rootPath = Path.Combine(
        Path.GetTempPath(),
        $"darkvessels-preview-store-{Guid.NewGuid():N}");

    [Fact]
    public async Task StoreAsync_WhenPngIsValid_PublishesOpaqueReferenceAndReadsTheSameContent()
    {
        var store = CreateStore();
        var png = CreatePng(width: 32, height: 16);

        var stored = await store.StoreAsync(
            new MemoryStream(png),
            CreateRequest(maximumBytes: 1024),
            CancellationToken.None);

        Assert.NotNull(stored);
        Assert.StartsWith("preview://v1/", stored.PreviewReference, StringComparison.Ordinal);
        Assert.EndsWith(".png", stored.PreviewReference, StringComparison.Ordinal);
        var token = stored.PreviewReference["preview://v1/".Length..^".png".Length];
        Assert.Equal(64, token.Length);
        Assert.All(token, character => Assert.True(
            char.IsAsciiDigit(character) || character is >= 'a' and <= 'f'));
        Assert.DoesNotContain(_rootPath, stored.PreviewReference, StringComparison.Ordinal);
        Assert.Equal("image/png", stored.ContentType);
        Assert.Equal(png.Length, stored.ByteCount);
        Assert.Equal(32, stored.Width);
        Assert.Equal(16, stored.Height);

        var publishedFile = Assert.Single(Directory.EnumerateFiles(_rootPath));
        Assert.EndsWith(".png", publishedFile, StringComparison.Ordinal);
        Assert.DoesNotContain("tmp", Path.GetFileName(publishedFile), StringComparison.OrdinalIgnoreCase);
        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
                File.GetUnixFileMode(_rootPath));
            Assert.Equal(
                UnixFileMode.UserRead | UnixFileMode.UserWrite,
                File.GetUnixFileMode(publishedFile));
        }

        var content = await store.ReadAsync(
            stored.PreviewReference,
            maximumBytes: 1024,
            CancellationToken.None);

        Assert.NotNull(content);
        Assert.Equal("image/png", content.ContentType);
        Assert.Equal(png, content.Content);
        Assert.Equal(32, content.Width);
        Assert.Equal(16, content.Height);
    }

    [Fact]
    public async Task StoreAsync_WhenContentTypeOrByteLimitIsInvalid_RejectsWithoutLeavingAFile()
    {
        var store = CreateStore();
        var png = CreatePng(width: 32, height: 16);

        var wrongType = await store.StoreAsync(
            new MemoryStream(png),
            new ProviderPreviewStorageRequest("image/jpeg", 256, 256, 1024),
            CancellationToken.None);
        var oversized = await store.StoreAsync(
            new MemoryStream(png),
            CreateRequest(maximumBytes: png.Length - 1),
            CancellationToken.None);

        Assert.Null(wrongType);
        Assert.Null(oversized);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_rootPath));
    }

    [Fact]
    public async Task StoreAsync_WhenPngStructureOrDimensionsAreInvalid_RejectsWithoutLeavingAFile()
    {
        var store = CreateStore();
        var invalidPngs = new[]
        {
            Mutate(CreatePng(32, 16), content => content[0] = 0),
            Mutate(CreatePng(32, 16), content => BinaryPrimitives.WriteUInt32BigEndian(content.AsSpan(8, 4), 12)),
            Mutate(CreatePng(32, 16), content => content[12] = (byte)'X'),
            Mutate(CreatePng(32, 16), content => BinaryPrimitives.WriteUInt32BigEndian(content.AsSpan(16, 4), 0)),
            CreatePng(31, 16),
            CreatePng(32, 15),
            CreatePng(257, 16),
            CreatePng(32, 16, bitDepth: 16),
            CreatePng(32, 16, colorType: 2),
            CreatePng(32, 16, includeImageData: false),
            CreatePng(32, 16, imageDataOverride: [1, 2, 3]),
            Mutate(CreatePng(32, 16), content => content[29] ^= 1),
            Mutate(CreatePng(32, 16), content => content[^1] = 0),
            [.. CreatePng(32, 16), 0]
        };

        foreach (var invalidPng in invalidPngs)
        {
            var outcome = await store.StoreAsync(
                new MemoryStream(invalidPng),
                CreateRequest(),
                CancellationToken.None);

            Assert.Null(outcome);
        }

        Assert.Empty(Directory.EnumerateFileSystemEntries(_rootPath));
    }

    [Fact]
    public async Task StoreAsync_WhenIdatHasTrailingBytes_PublishesOnlyCanonicalDecodedImage()
    {
        var store = CreateStore();
        var canonical = CreatePng(32, 16);
        var withTrailingIdatBytes = CreatePng(
            32,
            16,
            imageDataOverride: [.. CompressRgbaScanlines(32, 16), 1, 2, 3, 4]);

        var stored = await store.StoreAsync(
            new MemoryStream(withTrailingIdatBytes),
            CreateRequest(),
            CancellationToken.None);
        var content = await store.ReadAsync(
            Assert.IsType<StoredProviderPreview>(stored).PreviewReference,
            maximumBytes: 1024,
            CancellationToken.None);

        Assert.NotEqual(withTrailingIdatBytes, content!.Content);
        Assert.Equal(canonical, content.Content);
        Assert.Equal(canonical.Length, stored.ByteCount);
    }

    [Fact]
    public async Task ReadAsync_WhenReferenceIsUnknownUnsafeMissingOrMalformed_ReturnsNoContent()
    {
        var store = CreateStore();
        var references = new[]
        {
            null,
            string.Empty,
            "fixture://v1/previews/example.png",
            "preview://v1/../../secret.png",
            $"preview://v1/{new string('A', 64)}.png",
            $"preview://v1/{new string('0', 64)}.jpg",
            $"preview://v1/{new string('0', 64)}.png?download=true",
            $"preview://v1/{new string('0', 64)}.png"
        };

        foreach (var reference in references)
        {
            Assert.Null(await store.ReadAsync(reference, maximumBytes: 1024, CancellationToken.None));
        }

        var malformedReference = $"preview://v1/{new string('1', 64)}.png";
        await File.WriteAllBytesAsync(
            Path.Combine(_rootPath, $"{new string('1', 64)}.png"),
            [1, 2, 3],
            CancellationToken.None);

        Assert.Null(await store.ReadAsync(
            malformedReference,
            maximumBytes: 1024,
            CancellationToken.None));
    }

    [Fact]
    public async Task ReadAsync_WhenKnownPreviewExceedsTheReadLimitByOneByte_ReturnsNoContent()
    {
        var store = CreateStore();
        var png = CreatePng(width: 32, height: 16);
        var stored = await store.StoreAsync(
            new MemoryStream(png),
            CreateRequest(),
            CancellationToken.None);

        var content = await store.ReadAsync(
            Assert.IsType<StoredProviderPreview>(stored).PreviewReference,
            maximumBytes: png.Length - 1,
            CancellationToken.None);

        Assert.Null(content);
        Assert.Single(Directory.EnumerateFiles(_rootPath));
    }

    [Fact]
    public async Task DeleteAsync_WhenOpaqueReferenceWasPublished_RemovesOnlyThatPreview()
    {
        var store = CreateStore();
        var first = await store.StoreAsync(
            new MemoryStream(CreatePng(32, 16)),
            CreateRequest(),
            CancellationToken.None);
        var second = await store.StoreAsync(
            new MemoryStream(CreatePng(32, 16)),
            CreateRequest(),
            CancellationToken.None);

        var deleted = await store.DeleteAsync(
            Assert.IsType<StoredProviderPreview>(first).PreviewReference,
            CancellationToken.None);

        Assert.True(deleted);
        Assert.Null(await store.ReadAsync(first.PreviewReference, maximumBytes: 1024, CancellationToken.None));
        Assert.NotNull(await store.ReadAsync(
            Assert.IsType<StoredProviderPreview>(second).PreviewReference,
            maximumBytes: 1024,
            CancellationToken.None));
    }

    [Fact]
    public async Task DeleteAsync_WhenReferenceIsUnsafeMissingOrASymbolicLink_RefusesDeletion()
    {
        var store = CreateStore();
        var targetPath = $"{_rootPath}-target.png";
        var token = new string('3', 64);
        var linkPath = Path.Combine(_rootPath, $"{token}.png");
        await File.WriteAllBytesAsync(targetPath, CreatePng(32, 16), CancellationToken.None);
        File.CreateSymbolicLink(linkPath, targetPath);

        try
        {
            Assert.False(await store.DeleteAsync("preview://v1/../../secret.png", CancellationToken.None));
            Assert.False(await store.DeleteAsync($"preview://v1/{new string('4', 64)}.png", CancellationToken.None));
            Assert.False(await store.DeleteAsync($"preview://v1/{token}.png", CancellationToken.None));
            Assert.True(File.Exists(targetPath));
            Assert.True(File.Exists(linkPath));
        }
        finally
        {
            File.Delete(linkPath);
            File.Delete(targetPath);
        }
    }

    [Fact]
    public async Task CleanupTemporaryFilesAsync_WhenOnlyStalePrivateStagingFilesAreEligible_DeletesThemWithoutTouchingPublishedOrUnknownFiles()
    {
        var store = CreateStore();
        var nowUtc = new DateTimeOffset(2026, 11, 17, 12, 0, 0, TimeSpan.Zero);
        var stalePath = Path.Combine(_rootPath, $".preview-{Guid.NewGuid():N}.tmp");
        var freshPath = Path.Combine(_rootPath, $".preview-{Guid.NewGuid():N}.tmp");
        var unknownPath = Path.Combine(_rootPath, ".preview-not-a-generated-token.tmp");
        await File.WriteAllBytesAsync(stalePath, [1], CancellationToken.None);
        await File.WriteAllBytesAsync(freshPath, [2], CancellationToken.None);
        await File.WriteAllBytesAsync(unknownPath, [3], CancellationToken.None);
        File.SetLastWriteTimeUtc(stalePath, nowUtc.AddHours(-25).UtcDateTime);
        File.SetLastWriteTimeUtc(freshPath, nowUtc.AddHours(-23).UtcDateTime);
        var stored = await store.StoreAsync(
            new MemoryStream(CreatePng(32, 16)),
            CreateRequest(),
            CancellationToken.None);

        var cleanup = await store.CleanupTemporaryFilesAsync(
            nowUtc.AddHours(-24),
            CancellationToken.None);

        Assert.Equal(1, cleanup.EligibleFileCount);
        Assert.Equal(1, cleanup.DeletedFileCount);
        Assert.Equal(0, cleanup.FailedFileCount);
        Assert.False(File.Exists(stalePath));
        Assert.True(File.Exists(freshPath));
        Assert.True(File.Exists(unknownPath));
        Assert.NotNull(await store.ReadAsync(
            Assert.IsType<StoredProviderPreview>(stored).PreviewReference,
            maximumBytes: 1024,
            CancellationToken.None));
    }

    [Fact]
    public async Task CleanupTemporaryFilesAsync_WhenAStaleCandidateIsASymbolicLink_LeavesTheLinkAndItsTargetUntouched()
    {
        var store = CreateStore();
        var targetPath = $"{_rootPath}-retention-target.tmp";
        var linkPath = Path.Combine(_rootPath, $".preview-{Guid.NewGuid():N}.tmp");
        await File.WriteAllBytesAsync(targetPath, [1], CancellationToken.None);
        File.CreateSymbolicLink(linkPath, targetPath);

        try
        {
            File.SetLastWriteTimeUtc(targetPath, new DateTime(2026, 11, 16, 11, 0, 0, DateTimeKind.Utc));

            var cleanup = await store.CleanupTemporaryFilesAsync(
                new DateTimeOffset(2026, 11, 16, 12, 0, 0, TimeSpan.Zero),
                CancellationToken.None);

            Assert.Equal(0, cleanup.EligibleFileCount);
            Assert.Equal(0, cleanup.DeletedFileCount);
            Assert.Equal(0, cleanup.FailedFileCount);
            Assert.True(File.Exists(linkPath));
            Assert.True(File.Exists(targetPath));
        }
        finally
        {
            File.Delete(linkPath);
            File.Delete(targetPath);
        }
    }

    [Fact]
    public async Task ReadAsync_WhenOpaqueFileIsASymbolicLink_ReturnsNoContent()
    {
        var store = CreateStore();
        var targetPath = $"{_rootPath}-target.png";
        var token = new string('2', 64);
        var linkPath = Path.Combine(_rootPath, $"{token}.png");
        await File.WriteAllBytesAsync(targetPath, CreatePng(32, 16), CancellationToken.None);
        File.CreateSymbolicLink(linkPath, targetPath);

        try
        {
            var content = await store.ReadAsync(
                $"preview://v1/{token}.png",
                maximumBytes: 1024,
                CancellationToken.None);

            Assert.Null(content);
        }
        finally
        {
            File.Delete(linkPath);
            File.Delete(targetPath);
        }
    }

    [Fact]
    public void Constructor_WhenConfiguredRootIsASymbolicLink_RejectsConfiguration()
    {
        var targetPath = $"{_rootPath}-target";
        var linkPath = $"{_rootPath}-link";
        Directory.CreateDirectory(targetPath);
        Directory.CreateSymbolicLink(linkPath, targetPath);

        try
        {
            Assert.Throws<ArgumentException>(() => new FileSystemProviderPreviewStore(linkPath));
        }
        finally
        {
            Directory.Delete(linkPath);
            Directory.Delete(targetPath, recursive: true);
        }
    }

    [Fact]
    public async Task StoreAsync_WhenRootIsReplacedByASymbolicLink_RejectsBeforeWriting()
    {
        var store = CreateStore();
        var targetPath = $"{_rootPath}-target";
        Directory.Delete(_rootPath);
        Directory.CreateDirectory(targetPath);
        Directory.CreateSymbolicLink(_rootPath, targetPath);

        try
        {
            await Assert.ThrowsAsync<IOException>(() => store.StoreAsync(
                new MemoryStream(CreatePng(32, 16)),
                CreateRequest(),
                CancellationToken.None));
            Assert.Empty(Directory.EnumerateFileSystemEntries(targetPath));
        }
        finally
        {
            Directory.Delete(_rootPath);
            Directory.Delete(targetPath, recursive: true);
        }
    }

    [Fact]
    public async Task StoreAsync_WhenCancelledAfterAPartialRead_DeletesTheTemporaryFile()
    {
        var store = CreateStore();
        using var cancellation = new CancellationTokenSource();
        await using var source = new FirstChunkThenBlockStream(CreatePng(width: 32, height: 16));
        var storeTask = store.StoreAsync(source, CreateRequest(), cancellation.Token);
        await source.WaitUntilBlockedAsync();

        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => storeTask);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_rootPath));
    }

    [Fact]
    public void StorageRequest_WhenLimitsExceedTheApplicationBoundary_RejectsConfiguration()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ProviderPreviewStorageRequest("image/png", 1025, 1024, 2 * 1024 * 1024));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ProviderPreviewStorageRequest("image/png", 1024, 1025, 2 * 1024 * 1024));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ProviderPreviewStorageRequest("image/png", 1024, 1024, (2 * 1024 * 1024) + 1));
    }

    public void Dispose()
    {
        if (Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, recursive: true);
        }
    }

    private FileSystemProviderPreviewStore CreateStore() => new(_rootPath);

    private static ProviderPreviewStorageRequest CreateRequest(long maximumBytes = 1024) =>
        new("image/png", 32, 16, maximumBytes);

    private static byte[] Mutate(byte[] content, Action<byte[]> mutation)
    {
        mutation(content);
        return content;
    }

    private static byte[] CreatePng(
        int width,
        int height,
        byte bitDepth = 8,
        byte colorType = 6,
        bool includeImageData = true,
        byte[]? imageDataOverride = null)
    {
        using var output = new MemoryStream();
        output.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);

        var header = new byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(0, 4), checked((uint)width));
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(4, 4), checked((uint)height));
        header[8] = bitDepth;
        header[9] = colorType;
        WriteChunk(output, "IHDR"u8, header);

        if (includeImageData)
        {
            var imageData = imageDataOverride ?? CompressRgbaScanlines(width, height);
            WriteChunk(output, "IDAT"u8, imageData);
        }

        WriteChunk(output, "IEND"u8, []);
        return output.ToArray();
    }

    private static byte[] CompressRgbaScanlines(int width, int height)
    {
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            var scanline = new byte[checked((width * 4) + 1)];
            for (var row = 0; row < height; row++)
            {
                zlib.Write(scanline);
            }
        }

        return compressed.ToArray();
    }

    private static void WriteChunk(Stream output, ReadOnlySpan<byte> chunkType, ReadOnlySpan<byte> chunkData)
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

    private static uint CalculateCrc32(ReadOnlySpan<byte> chunkType, ReadOnlySpan<byte> chunkData)
    {
        var crc = UpdateCrc32(uint.MaxValue, chunkType);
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

    private sealed class FirstChunkThenBlockStream(byte[] content) : Stream
    {
        private readonly TaskCompletionSource _blocked = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private bool _firstRead = true;

        public Task WaitUntilBlockedAsync() => _blocked.Task;

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override async ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default)
        {
            if (_firstRead)
            {
                _firstRead = false;
                var count = Math.Min(16, Math.Min(buffer.Length, content.Length));
                content.AsMemory(0, count).CopyTo(buffer);
                return count;
            }

            _blocked.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return 0;
        }

        public override void Flush() => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
