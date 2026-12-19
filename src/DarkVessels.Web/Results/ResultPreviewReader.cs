using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Providers;

namespace DarkVessels.Web.Results;

public sealed class ResultPreviewReader(
    IResultPreviewProvider fixtures,
    IProviderPreviewStore? store = null)
{
    public async Task<ResultPreviewContent?> ReadAsync(InvestigationResult result, CancellationToken cancellationToken)
    {
        if (result.SourceMode == "fixture")
        {
            return fixtures.Find(result.PreviewReference);
        }

        if (result.SourceMode != "live" || store is null)
        {
            return null;
        }

        try
        {
            var image = await store.ReadAsync(result.PreviewReference, 2 * 1024 * 1024, cancellationToken);
            return image is { ContentType: "image/png", Width: 256, Height: 256 }
                ? new ResultPreviewContent(image.ContentType, image.Content)
                : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
