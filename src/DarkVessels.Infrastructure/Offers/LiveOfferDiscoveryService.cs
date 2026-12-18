using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Offers;
using DarkVessels.Domain.Selections;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Providers;
using DarkVessels.Infrastructure.Selections;

namespace DarkVessels.Infrastructure.Offers;

public sealed class LiveOfferDiscoveryService(
    PostGisAoiValidator validator,
    AoiAreaLimit limit,
    IInvestigationDataProvider provider,
    ProviderRequestBounds bounds) : IDataSelectionOfferDiscoveryService
{
    public async Task<FixtureOfferSearchResult> DiscoverAsync(
        PersistedDataSelection selection,
        CancellationToken cancellationToken)
    {
        if (selection.SourceMode != "live" || selection.RequestedCollections is not ["sentinel-1"] ||
            !ProviderTerminalOutcomeProcessor.TryCreateDateRange(selection, out var dates) ||
            !ProviderTerminalOutcomeProcessor.TryCreateAreaOfInterest(selection, out var area) ||
            !(await validator.ValidateAsync(area!, limit, cancellationToken)).IsValid)
        {
            return FixtureOfferSearchResult.Unmatched;
        }

        var outcome = await provider.FindOffersAsync(
            new ProviderOfferSearchRequest(area!, dates!, "sentinel-1", bounds), cancellationToken);
        if (outcome is not ProviderOffersFound found)
        {
            return FixtureOfferSearchResult.Unmatched with { SearchFailed = outcome is ProviderOfferSearchFailure };
        }

        var offers = found.Offers.Select(offer => new FixtureOffer(
            string.Empty, offer.OfferId, offer.Collection, offer.AcquiredAtUtc,
            offer.SourceIdentifier, offer.SpatialContext,
            new SimulatedQuote("DKK", 1250m, "Simulated quote — no payment is taken"),
            string.Empty)).ToArray();
        return new FixtureOfferSearchResult(false, offers);
    }
}
