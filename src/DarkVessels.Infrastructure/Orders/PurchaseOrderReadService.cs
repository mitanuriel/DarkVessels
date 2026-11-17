using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Infrastructure.Orders;

public interface IPurchaseOrderReadService
{
    Task<IReadOnlyList<VisiblePurchaseOrderSummary>> ListVisibleAsync(
        RequestingUser requester,
        CancellationToken cancellationToken = default);

    Task<PurchaseOrder?> FindVisibleAsync(
        Guid orderId,
        RequestingUser requester,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// The deliberately narrow data contract for a customer-facing order index.
/// It excludes ownership, organisation, confirmation, correlation, result,
/// preview, and source-identifier values.
/// </summary>
public sealed record VisiblePurchaseOrderSummary(
    Guid OrderId,
    string Collection,
    string SourceMode,
    InvestigationState FulfilmentState,
    DateTimeOffset AcquiredAtUtc);

/// <summary>
/// Applies the customer-facing purchase-order visibility rule without exposing
/// customer data to a platform operator.
/// </summary>
public sealed class PurchaseOrderReadService(DbContextOptions<DataSelectionDbContext> options) : IPurchaseOrderReadService
{
    public async Task<IReadOnlyList<VisiblePurchaseOrderSummary>> ListVisibleAsync(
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

        return await visibleOrders
            .OrderBy(order => order.Id)
            .Select(order => new VisiblePurchaseOrderSummary(
                order.Id,
                order.SelectedOffer.Collection,
                order.SelectedOffer.SourceMode,
                order.Investigation.State,
                order.SelectedOffer.AcquiredAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<PurchaseOrder?> FindVisibleAsync(
        Guid orderId,
        RequestingUser requester,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(orderId, Guid.Empty);
        ArgumentNullException.ThrowIfNull(requester);

        await using var database = new DataSelectionDbContext(options);
        var orders = database.PurchaseOrders
            .AsNoTracking()
            .Include(order => order.Investigation.Result)
            .Include(order => order.Investigation.Events)
            .Include(order => order.OperationalReview);

        var visibleOrders = GetVisibleOrders(orders, requester);
        return visibleOrders is null
            ? null
            : await visibleOrders.SingleOrDefaultAsync(order => order.Id == orderId, cancellationToken);
    }

    private static IQueryable<PurchaseOrder>? GetVisibleOrders(
        IQueryable<PurchaseOrder> orders,
        RequestingUser requester) => requester.Role switch
        {
            PlatformRole.Buyer => orders.Where(order =>
                order.OwnerUserId == requester.UserId &&
                order.OrganisationId == requester.OrganisationId),
            PlatformRole.MaritimeAnalyst => orders.Where(order =>
                order.OrganisationId == requester.OrganisationId),
            _ => null
        };
}
