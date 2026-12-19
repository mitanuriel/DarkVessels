using System.Text.Json;
using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Access;
using DarkVessels.Infrastructure.Orders;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Results;
using DarkVessels.Web.Identity;
using DarkVessels.Web.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DarkVessels.Web.Pages.Results;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Authorize(Roles = nameof(PlatformRole.Buyer) + "," + nameof(PlatformRole.MaritimeAnalyst))]
public sealed class DetailsModel(
    RequestingUserFactory requestingUserFactory,
    IPurchaseOrderReadService purchaseOrderReadService,
    IDataSelectionReadService dataSelectionReadService,
    DarkVessels.Web.Selections.SelectionReviewAoiGeoJsonSerializer serializer,
    ResultPreviewReader previews,
    IFixtureResultMarkerCatalog resultMarkerCatalog) : PageModel
{
    public string? AoiGeoJson { get; private set; }

    public int? PreviewBytes { get; private set; }

    public ResultReviewView? Result { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid orderId, CancellationToken cancellationToken)
    {
        if (orderId == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var requester = requestingUserFactory.Create(User);
            var order = await purchaseOrderReadService.FindVisibleAsync(orderId, requester, cancellationToken);
            if (!TryGetSucceededResult(order, out var investigationResult))
            {
                return NotFound();
            }

            var selection = await dataSelectionReadService.FindVisibleAsync(
                order!.SelectionId,
                requester,
                cancellationToken);
            if (selection is null)
            {
                return NotFound();
            }

            PreviewBytes = (await previews.ReadAsync(investigationResult, cancellationToken))?.Content.Length;
            if (PreviewBytes.HasValue && investigationResult.SourceMode == "live" && selection.AreaOfInterest is { } area)
            {
                AoiGeoJson = serializer.TrySerialize(area).GeoJson;
            }

            Result = ResultReviewView.Create(
                order,
                selection,
                investigationResult,
                PreviewBytes.HasValue,
                resultMarkerCatalog.FindFor(investigationResult));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        return Page();
    }

    private static bool TryGetSucceededResult(
        PurchaseOrder? order,
        out InvestigationResult investigationResult)
    {
        if (order?.Investigation.State == InvestigationState.Succeeded &&
            order.Investigation.Result is not null)
        {
            investigationResult = order.Investigation.Result;
            return true;
        }

        investigationResult = null!;
        return false;
    }
}

public sealed record ResultReviewView(
    InvestigationState State,
    string SourceMode,
    string Collection,
    double? TileCloudPercent,
    string SourceIdentifier,
    DateTimeOffset AcquiredAtUtc,
    DateOnly StartDate,
    DateOnly EndDate,
    ResultAoiBounds? AoiBounds,
    string ElapsedTime,
    string ProcessingSummary,
    bool HasPreview,
    IReadOnlyList<ResultMapMarkerView> Markers)
{
    private static readonly JsonSerializerOptions MarkerJsonOptions = new(JsonSerializerDefaults.Web);

    public bool IsFixture => string.Equals(SourceMode, "fixture", StringComparison.Ordinal);

    public bool HasMarkers => Markers.Count > 0;

    public string MarkerJson => JsonSerializer.Serialize(Markers, MarkerJsonOptions);

    public string PageTitle => IsFixture
        ? "Fixture investigation result"
        : Collection == "sentinel-2" ? "Live Sentinel-2 preview result" : "Live Sentinel-1 preview result";

    public static ResultReviewView Create(
        PurchaseOrder order,
        PersistedDataSelection selection,
        InvestigationResult result,
        bool hasPreview,
        IReadOnlyList<FixtureResultMarker> markers)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(markers);

        return new ResultReviewView(
            order.Investigation.State,
            result.SourceMode,
            order.SelectedOffer.Collection,
            order.SelectedOffer.TileCloudPercent,
            result.SourceIdentifier,
            result.AcquiredAtUtc,
            selection.StartDate,
            selection.EndDate,
            ResultAoiBounds.TryCreate(selection),
            FormatElapsedTime(order.Investigation.AcquiringAtUtc, order.Investigation.TerminalAtUtc),
            result.ProcessingSummary,
            hasPreview,
            markers.Select(marker => new ResultMapMarkerView(
                marker.Id,
                marker.Latitude,
                marker.Longitude,
                marker.Label)).ToArray());
    }

    private static string FormatElapsedTime(DateTimeOffset? acquiringAtUtc, DateTimeOffset? terminalAtUtc)
    {
        if (acquiringAtUtc is null || terminalAtUtc is null || terminalAtUtc < acquiringAtUtc)
        {
            return "Unavailable";
        }

        var elapsed = terminalAtUtc.Value - acquiringAtUtc.Value;
        return elapsed == TimeSpan.FromSeconds(1)
            ? "1 second"
            : $"{elapsed.TotalSeconds:0} seconds";
    }
}

public sealed record ResultMapMarkerView(
    string Id,
    double Latitude,
    double Longitude,
    string Label);

public sealed record ResultAoiBounds(
    double MinimumLongitude,
    double MinimumLatitude,
    double MaximumLongitude,
    double MaximumLatitude)
{
    public static ResultAoiBounds? TryCreate(PersistedDataSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);

        var envelope = selection.AreaOfInterest?.EnvelopeInternal;
        if (envelope is null ||
            !double.IsFinite(envelope.MinX) ||
            !double.IsFinite(envelope.MinY) ||
            !double.IsFinite(envelope.MaxX) ||
            !double.IsFinite(envelope.MaxY))
        {
            return null;
        }

        return new ResultAoiBounds(
            envelope.MinX,
            envelope.MinY,
            envelope.MaxX,
            envelope.MaxY);
    }
}
