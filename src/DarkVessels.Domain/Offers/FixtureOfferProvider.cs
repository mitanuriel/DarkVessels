namespace DarkVessels.Domain.Offers;

public sealed record FixtureOffer(
    string SelectionId,
    string OfferId,
    string Collection,
    DateTimeOffset AcquiredAtUtc,
    string SourceIdentifier);

public sealed class FixtureOfferProvider
{
    private readonly IReadOnlyDictionary<string, IReadOnlyList<FixtureOffer>> _offersBySelection;

    public FixtureOfferProvider(IEnumerable<FixtureOffer> offers)
    {
        ArgumentNullException.ThrowIfNull(offers);

        _offersBySelection = offers
            .GroupBy(offer => offer.SelectionId, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<FixtureOffer>)group.ToArray(),
                StringComparer.Ordinal);
    }

    public IReadOnlyList<FixtureOffer> FindOffers(string selectionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(selectionId);

        return _offersBySelection.TryGetValue(selectionId, out var offers)
            ? offers
            : Array.Empty<FixtureOffer>();
    }
}
