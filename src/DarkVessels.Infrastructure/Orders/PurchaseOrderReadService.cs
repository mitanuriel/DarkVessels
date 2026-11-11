using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Infrastructure.Orders;

public interface IPurchaseOrderReadService
{
    Task<PurchaseOrder?> FindVisibleAsync(
        Guid orderId,
        RequestingUser requester,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Applies the customer-facing purchase-order visibility rule without exposing
/// customer data to a platform operator.
/// </summary>
public sealed class PurchaseOrderReadService(DbContextOptions<DataSelectionDbContext> options) : IPurchaseOrderReadService
{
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
            .Include(order => order.Investigation)
            .ThenInclude(investigation => investigation.Result);

        return requester.Role switch
        {
            PlatformRole.Buyer => await orders.SingleOrDefaultAsync(order =>
                order.Id == orderId &&
                order.OwnerUserId == requester.UserId &&
                order.OrganisationId == requester.OrganisationId,
                cancellationToken),
            PlatformRole.MaritimeAnalyst => await orders.SingleOrDefaultAsync(order =>
                order.Id == orderId &&
                order.OrganisationId == requester.OrganisationId,
                cancellationToken),
            _ => null
        };
    }
}
