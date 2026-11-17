using System.Globalization;
using DarkVessels.Domain.Access;
using DarkVessels.Infrastructure.Performance;
using DarkVessels.Web.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DarkVessels.Web.Pages.Performance;

[Authorize(Roles = nameof(PlatformRole.Buyer) + "," + nameof(PlatformRole.MaritimeAnalyst))]
public sealed class IndexModel(
    RequestingUserFactory requestingUserFactory,
    IPerformanceEvidenceReadService performanceEvidenceReadService) : PageModel
{
    public IReadOnlyList<PerformanceEvidenceRun> Runs { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Runs = await performanceEvidenceReadService.ListVisibleAsync(
            requestingUserFactory.Create(User),
            cancellationToken);
    }

    public static string FormatDuration(TimeSpan? duration) => duration is null
        ? "Unavailable"
        : $"{duration.Value.TotalMilliseconds.ToString("0.###", CultureInfo.InvariantCulture)} ms";

    public static string FormatCount(long? count) => count is null
        ? "Unavailable"
        : count.Value.ToString(CultureInfo.InvariantCulture);

    public static string FormatBounds(PerformanceEvidenceRun run)
    {
        ArgumentNullException.ThrowIfNull(run);

        var selection = run.AoiBounds is { } aoi
            ? $"AOI W {aoi.MinimumLongitude.ToString("F4", CultureInfo.InvariantCulture)}, " +
              $"S {aoi.MinimumLatitude.ToString("F4", CultureInfo.InvariantCulture)}, " +
              $"E {aoi.MaximumLongitude.ToString("F4", CultureInfo.InvariantCulture)}, " +
              $"N {aoi.MaximumLatitude.ToString("F4", CultureInfo.InvariantCulture)}; "
            : "AOI unavailable; ";
        var acquisition = run.MaximumPreviewWidthPixels is { } width &&
            run.MaximumPreviewHeightPixels is { } height &&
            run.MaximumPreviewBytes is { } maximumBytes &&
            run.AcquisitionTimeout is { } timeout
            ? $"preview max {width}×{height} px, {maximumBytes.ToString(CultureInfo.InvariantCulture)} bytes, {FormatDuration(timeout)} timeout"
            : "acquisition bounds unavailable";
        return selection +
            $"{run.StartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} to " +
            $"{run.EndDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}; " +
            acquisition;
    }
}
