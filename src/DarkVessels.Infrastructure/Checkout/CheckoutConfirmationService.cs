using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Offers;
using DarkVessels.Infrastructure.Access;
using DarkVessels.Infrastructure.Offers;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DarkVessels.Infrastructure.Checkout;

/// <summary>
/// Confirms a simulated checkout only from trusted identity, a visible
/// persisted selection, and a freshly rediscovered fixture offer.
/// </summary>
public interface ICheckoutConfirmationService
{
    Task<CheckoutConfirmationResult> ConfirmAsync(
        RequestingUser requester,
        CheckoutConfirmation confirmation,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Avoids distinguishing an unavailable offer from an invisible selection.
/// </summary>
public sealed record CheckoutConfirmationResult(Guid? OrderId)
{
    public bool IsConfirmed => OrderId is not null;

    public static CheckoutConfirmationResult Confirmed(Guid orderId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(orderId, Guid.Empty);
        return new(orderId);
    }

    public static CheckoutConfirmationResult Unavailable { get; } = new((Guid?)null);
}

public sealed class CheckoutConfirmationService(
    DbContextOptions<DataSelectionDbContext> options,
    IDataSelectionOfferDiscoveryService offerDiscoveryService,
    Func<Guid> createId,
    TimeProvider? timeProvider = null) : ICheckoutConfirmationService
{
    private const string CheckoutConfirmationConstraintName = "ux_purchase_orders_checkout_confirmation_id";

    public async Task<CheckoutConfirmationResult> ConfirmAsync(
        RequestingUser requester,
        CheckoutConfirmation confirmation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requester);
        ArgumentNullException.ThrowIfNull(confirmation);

        if (requester.Role is not (PlatformRole.Buyer or PlatformRole.MaritimeAnalyst))
        {
            return CheckoutConfirmationResult.Unavailable;
        }

        var existingOrder = await FindReplayOrderAsync(requester, confirmation, cancellationToken);
        if (existingOrder is not null)
        {
            return CheckoutConfirmationResult.Confirmed(existingOrder.Id);
        }

        try
        {
            return await CreateNewOrderAsync(requester, confirmation, cancellationToken);
        }
        catch (DbUpdateException exception) when (IsCheckoutConfirmationUniqueViolation(exception))
        {
            var replayedOrder = await FindReplayOrderAsync(requester, confirmation, cancellationToken);
            return replayedOrder is null
                ? CheckoutConfirmationResult.Unavailable
                : CheckoutConfirmationResult.Confirmed(replayedOrder.Id);
        }
    }

    private async Task<CheckoutConfirmationResult> CreateNewOrderAsync(
        RequestingUser requester,
        CheckoutConfirmation confirmation,
        CancellationToken cancellationToken)
    {
        await using var database = new DataSelectionDbContext(options);
        var selection = await DataSelectionVisibility.VisibleTo(database.DataSelections.AsNoTracking(), requester)
            .SingleOrDefaultAsync(candidate => candidate.Id == confirmation.SelectionId, cancellationToken);
        if (selection is null)
        {
            return CheckoutConfirmationResult.Unavailable;
        }

        var selectedOffer = (await offerDiscoveryService.DiscoverAsync(selection, cancellationToken))
            .Offers
            .SingleOrDefault(offer => string.Equals(
                offer.OfferId,
                confirmation.SelectedOfferId,
                StringComparison.Ordinal));
        if (selectedOffer is null)
        {
            return CheckoutConfirmationResult.Unavailable;
        }

        var order = PurchaseOrder.Create(
            NextId(),
            confirmation,
            requester.UserId,
            requester.OrganisationId,
            CreateSnapshot(selection.SourceMode, selectedOffer),
            NextId(),
            NextId(),
            Clock);

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        database.PurchaseOrders.Add(order);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return CheckoutConfirmationResult.Confirmed(order.Id);
    }

    private async Task<PurchaseOrder?> FindReplayOrderAsync(
        RequestingUser requester,
        CheckoutConfirmation confirmation,
        CancellationToken cancellationToken)
    {
        await using var database = new DataSelectionDbContext(options);
        return await database.PurchaseOrders
            .AsNoTracking()
            .SingleOrDefaultAsync(order =>
                order.CheckoutConfirmationId == confirmation.ConfirmationId &&
                order.SelectionId == confirmation.SelectionId &&
                order.SelectedOffer.OfferId == confirmation.SelectedOfferId &&
                order.OwnerUserId == requester.UserId &&
                order.OrganisationId == requester.OrganisationId,
                cancellationToken);
    }

    private Guid NextId()
    {
        var id = createId();
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty, "createId");
        return id;
    }

    private TimeProvider Clock => timeProvider ?? TimeProvider.System;

    private static SelectedOfferSnapshot CreateSnapshot(string sourceMode, FixtureOffer offer) => new(
        SourceMode: sourceMode,
        OfferId: offer.OfferId,
        Collection: offer.Collection,
        AcquiredAtUtc: offer.AcquiredAtUtc,
        SourceIdentifier: offer.SourceIdentifier,
        SpatialContext: new OfferSpatialContext(
            offer.SpatialContext.MinimumLongitude,
            offer.SpatialContext.MinimumLatitude,
            offer.SpatialContext.MaximumLongitude,
            offer.SpatialContext.MaximumLatitude),
        SimulatedQuote: new SimulatedQuote(
            offer.SimulatedQuote.Currency,
            offer.SimulatedQuote.Amount,
            offer.SimulatedQuote.Label),
        FixtureOutcomeId: sourceMode == "live" ? null : offer.FixtureOutcomeId,
        TileCloudPercent: offer.TileCloudPercent);

    private static bool IsCheckoutConfirmationUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: CheckoutConfirmationConstraintName
        };
}
