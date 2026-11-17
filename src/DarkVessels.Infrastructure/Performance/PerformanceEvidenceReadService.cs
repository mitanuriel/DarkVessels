using DarkVessels.Domain.Access;
using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.Performance;

/// <summary>
/// Reads comparison-safe, completed-run evidence through the same ownership
/// boundary as customer orders. A null measurement is deliberately preserved
/// for the presentation layer as unavailable.
/// </summary>
public interface IPerformanceEvidenceReadService
{
    Task<IReadOnlyList<PerformanceEvidenceRun>> ListVisibleAsync(
        RequestingUser requester,
        CancellationToken cancellationToken = default);
}

public sealed record PerformanceEvidenceRun(
    Guid OrderId,
    InvestigationState State,
    string SourceMode,
    string Collection,
    DateOnly StartDate,
    DateOnly EndDate,
    PerformanceAoiBounds? AoiBounds,
    TimeSpan? CatalogueQueryDuration,
    TimeSpan? AcquisitionDuration,
    TimeSpan? ProcessingDuration,
    TimeSpan? TotalJobDuration,
    TimeSpan? QueueAge,
    int? RetryCount,
    int? ProductCount,
    long? TransferredOrProducedByteCount,
    int? MaximumPreviewWidthPixels,
    int? MaximumPreviewHeightPixels,
    long? MaximumPreviewBytes,
    TimeSpan? AcquisitionTimeout);

public sealed record PerformanceAoiBounds(
    double MinimumLongitude,
    double MinimumLatitude,
    double MaximumLongitude,
    double MaximumLatitude)
{
    internal static PerformanceAoiBounds? TryCreate(Polygon? areaOfInterest)
    {
        var envelope = areaOfInterest?.EnvelopeInternal;
        if (envelope is null ||
            !double.IsFinite(envelope.MinX) ||
            !double.IsFinite(envelope.MinY) ||
            !double.IsFinite(envelope.MaxX) ||
            !double.IsFinite(envelope.MaxY))
        {
            return null;
        }

        return new PerformanceAoiBounds(
            envelope.MinX,
            envelope.MinY,
            envelope.MaxX,
            envelope.MaxY);
    }
}

public sealed class PerformanceEvidenceReadService(
    DbContextOptions<DataSelectionDbContext> options) : IPerformanceEvidenceReadService
{
    public async Task<IReadOnlyList<PerformanceEvidenceRun>> ListVisibleAsync(
        RequestingUser requester,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requester);

        await using var database = new DataSelectionDbContext(options);
        var visibleOrders = GetVisibleOrders(database.PurchaseOrders.AsNoTracking(), requester);
        if (visibleOrders is null)
        {
            return [];
        }

        var records = await visibleOrders
            .Join(
                database.DataSelections.AsNoTracking(),
                order => order.SelectionId,
                selection => selection.Id,
                (order, selection) => new { order, selection })
            .Where(item =>
                item.order.Investigation.PerformanceEvidence != null &&
                (item.order.Investigation.State == InvestigationState.Succeeded ||
                 item.order.Investigation.State == InvestigationState.NoData ||
                 item.order.Investigation.State == InvestigationState.Failed))
            .OrderBy(item => item.order.Id)
            .Select(item => new PersistedPerformanceEvidenceRun(
                item.order.Id,
                item.order.Investigation.State,
                item.order.SelectedOffer.SourceMode,
                item.order.SelectedOffer.Collection,
                item.selection.StartDate,
                item.selection.EndDate,
                item.selection.AreaOfInterest,
                item.order.Investigation.PerformanceEvidence!.CatalogueQueryDuration,
                item.order.Investigation.PerformanceEvidence.AcquisitionDuration,
                item.order.Investigation.PerformanceEvidence.ProcessingDuration,
                item.order.Investigation.PerformanceEvidence.TotalJobDuration,
                item.order.Investigation.PerformanceEvidence.QueueAge,
                item.order.Investigation.PerformanceEvidence.RetryCount,
                item.order.Investigation.PerformanceEvidence.ProductCount,
                item.order.Investigation.PerformanceEvidence.TransferredOrProducedByteCount,
                item.order.Investigation.PerformanceEvidence.MaximumPreviewWidthPixels,
                item.order.Investigation.PerformanceEvidence.MaximumPreviewHeightPixels,
                item.order.Investigation.PerformanceEvidence.MaximumPreviewBytes,
                item.order.Investigation.PerformanceEvidence.AcquisitionTimeout))
            .ToListAsync(cancellationToken);

        return records.Select(item => new PerformanceEvidenceRun(
            item.OrderId,
            item.State,
            item.SourceMode,
            item.Collection,
            item.StartDate,
            item.EndDate,
            PerformanceAoiBounds.TryCreate(item.AreaOfInterest),
            item.CatalogueQueryDuration,
            item.AcquisitionDuration,
            item.ProcessingDuration,
            item.TotalJobDuration,
            item.QueueAge,
            item.RetryCount,
            item.ProductCount,
            item.TransferredOrProducedByteCount,
            item.MaximumPreviewWidthPixels,
            item.MaximumPreviewHeightPixels,
            item.MaximumPreviewBytes,
            item.AcquisitionTimeout)).ToArray();
    }

    private static IQueryable<DarkVessels.Domain.Checkout.PurchaseOrder>? GetVisibleOrders(
        IQueryable<DarkVessels.Domain.Checkout.PurchaseOrder> orders,
        RequestingUser requester) => requester.Role switch
        {
            PlatformRole.Buyer => orders.Where(order =>
                order.OwnerUserId == requester.UserId &&
                order.OrganisationId == requester.OrganisationId),
            PlatformRole.MaritimeAnalyst => orders.Where(order =>
                order.OrganisationId == requester.OrganisationId),
            _ => null
        };

    private sealed record PersistedPerformanceEvidenceRun(
        Guid OrderId,
        InvestigationState State,
        string SourceMode,
        string Collection,
        DateOnly StartDate,
        DateOnly EndDate,
        Polygon AreaOfInterest,
        TimeSpan? CatalogueQueryDuration,
        TimeSpan? AcquisitionDuration,
        TimeSpan? ProcessingDuration,
        TimeSpan? TotalJobDuration,
        TimeSpan? QueueAge,
        int? RetryCount,
        int? ProductCount,
        long? TransferredOrProducedByteCount,
        int? MaximumPreviewWidthPixels,
        int? MaximumPreviewHeightPixels,
        long? MaximumPreviewBytes,
        TimeSpan? AcquisitionTimeout);
}
