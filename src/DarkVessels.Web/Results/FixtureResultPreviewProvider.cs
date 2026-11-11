namespace DarkVessels.Web.Results;

/// <summary>
/// Resolves the one safe fixture preview through an opaque reference. It never
/// turns a stored reference into a filesystem path or a public static URL.
/// </summary>
public interface IResultPreviewProvider
{
    ResultPreviewContent? Find(string? previewReference);
}

public sealed record ResultPreviewContent(string ContentType, byte[] Content);

public sealed class FixtureResultPreviewProvider : IResultPreviewProvider
{
    private const string FixturePreviewReference = "fixture://v1/previews/fixture-s1-demo.svg";
    private const string FixturePreviewResourceName =
        "DarkVessels.Web.Fixtures.v1.previews.fixture-s1-demo.svg";
    private static readonly Lazy<ResultPreviewContent> FixturePreview = new(LoadFixturePreview);

    public ResultPreviewContent? Find(string? previewReference) =>
        string.Equals(previewReference, FixturePreviewReference, StringComparison.Ordinal)
            ? FixturePreview.Value
            : null;

    private static ResultPreviewContent LoadFixturePreview()
    {
        using var stream = typeof(FixtureResultPreviewProvider).Assembly
            .GetManifestResourceStream(FixturePreviewResourceName)
            ?? throw new InvalidOperationException(
                $"Embedded fixture preview '{FixturePreviewResourceName}' was not found.");
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return new ResultPreviewContent("image/svg+xml", buffer.ToArray());
    }
}
