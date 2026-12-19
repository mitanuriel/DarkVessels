using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Offers;
using DarkVessels.Infrastructure.Access;
using DarkVessels.Infrastructure.Checkout;
using DarkVessels.Infrastructure.Offers;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Web.Checkout;
using DarkVessels.Web.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NetTopologySuite.Geometries;

namespace DarkVessels.Web.Pages.Selections;

[Authorize(Roles = nameof(PlatformRole.Buyer) + "," + nameof(PlatformRole.MaritimeAnalyst))]
public sealed class CheckoutModel(
    RequestingUserFactory requestingUserFactory,
    IDataSelectionReadService dataSelectionReadService,
    IDataSelectionOfferDiscoveryService offerDiscoveryService,
    ICheckoutConfirmationEnvelopeProtector envelopeProtector,
    ICheckoutConfirmationService checkoutConfirmationService) : PageModel
{
    public PersistedDataSelection? Selection { get; private set; }

    public FixtureOffer? Offer { get; private set; }

    public CheckoutAoiSummary? AoiSummary { get; private set; }

    [BindProperty]
    public string? ConfirmationEnvelope { get; set; }

    public async Task<IActionResult> OnGetAsync(
        Guid selectionId,
        string? offerId,
        CancellationToken cancellationToken)
    {
        if (selectionId == Guid.Empty || string.IsNullOrWhiteSpace(offerId))
        {
            return NotFound();
        }

        RequestingUser requester;
        try
        {
            requester = requestingUserFactory.Create(User);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        var selection = await dataSelectionReadService.FindVisibleAsync(
            selectionId,
            requester,
            cancellationToken);
        if (selection is null)
        {
            return NotFound();
        }

        var offer = (await offerDiscoveryService.DiscoverAsync(selection, cancellationToken))
            .Offers
            .SingleOrDefault(candidate => string.Equals(candidate.OfferId, offerId, StringComparison.Ordinal));
        if (offer is null)
        {
            return NotFound();
        }

        Selection = selection;
        Offer = offer;
        AoiSummary = CheckoutAoiSummary.TryCreate(selection.AreaOfInterest);
        ConfirmationEnvelope = envelopeProtector.Protect(
            new CheckoutConfirmation(Guid.NewGuid(), selection.Id, offer.OfferId),
            requester);

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid selectionId, CancellationToken cancellationToken)
    {
        if (selectionId == Guid.Empty)
        {
            return NotFound();
        }

        RequestingUser requester;
        try
        {
            requester = requestingUserFactory.Create(User);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        if (!envelopeProtector.TryUnprotect(ConfirmationEnvelope ?? string.Empty, requester, out var confirmation) ||
            confirmation.SelectionId != selectionId)
        {
            return NotFound();
        }

        var result = await checkoutConfirmationService.ConfirmAsync(requester, confirmation, cancellationToken);
        return result.IsConfirmed
            ? RedirectToPage("/Orders/Details", new { orderId = result.OrderId })
            : NotFound();
    }
}

public sealed record CheckoutAoiSummary(
    double MinimumLongitude,
    double MinimumLatitude,
    double MaximumLongitude,
    double MaximumLatitude)
{
    public static CheckoutAoiSummary? TryCreate(Polygon? areaOfInterest)
    {
        if (areaOfInterest is null || areaOfInterest.IsEmpty)
        {
            return null;
        }

        var envelope = areaOfInterest.EnvelopeInternal;
        if (envelope.IsNull ||
            !double.IsFinite(envelope.MinX) ||
            !double.IsFinite(envelope.MinY) ||
            !double.IsFinite(envelope.MaxX) ||
            !double.IsFinite(envelope.MaxY))
        {
            return null;
        }

        return new CheckoutAoiSummary(envelope.MinX, envelope.MinY, envelope.MaxX, envelope.MaxY);
    }
}
