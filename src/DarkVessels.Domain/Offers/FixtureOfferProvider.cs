using DarkVessels.Domain.Checkout;

namespace DarkVessels.Domain.Offers;

public sealed record FixtureOffer(
    string FixtureCaseId,
    string OfferId,
    string Collection,
    DateTimeOffset AcquiredAtUtc,
    string SourceIdentifier,
    OfferSpatialContext SpatialContext,
    SimulatedQuote SimulatedQuote,
    string FixtureOutcomeId,
    double? TileCloudPercent = null);

/// <summary>
/// A bounded, safe geographical context for a catalogue offer. It is not a
/// fulfilled-result preview or an access-controlled stored AOI.
/// </summary>
public sealed record OfferSpatialContext
{
    private OfferSpatialContext()
    {
    }

    public OfferSpatialContext(
        double MinimumLongitude,
        double MinimumLatitude,
        double MaximumLongitude,
        double MaximumLatitude)
    {
        this.MinimumLongitude = MinimumLongitude;
        this.MinimumLatitude = MinimumLatitude;
        this.MaximumLongitude = MaximumLongitude;
        this.MaximumLatitude = MaximumLatitude;
    }

    public double MinimumLongitude { get; private set; }

    public double MinimumLatitude { get; private set; }

    public double MaximumLongitude { get; private set; }

    public double MaximumLatitude { get; private set; }
}

public sealed class FixtureOfferProvider
{
    private readonly IReadOnlyDictionary<string, IReadOnlyList<FixtureOffer>> _offersByFixtureCase;

    public FixtureOfferProvider(IEnumerable<FixtureOffer> offers, int maximumOffersPerSelection)
    {
        ArgumentNullException.ThrowIfNull(offers);
        if (maximumOffersPerSelection <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumOffersPerSelection),
                "The maximum fixture offers per selection must be positive.");
        }

        var offerSets = offers
            .Select(Validate)
            .GroupBy(offer => offer.FixtureCaseId, StringComparer.Ordinal)
            .ToArray();

        foreach (var offerSet in offerSets)
        {
            if (offerSet.Select(offer => offer.OfferId).Distinct(StringComparer.Ordinal).Count() != offerSet.Count())
            {
                throw new ArgumentException(
                    "A fixture case cannot contain duplicate offer identifiers.",
                    nameof(offers));
            }
        }

        _offersByFixtureCase = offerSets.ToDictionary(
            group => group.Key,
            group => (IReadOnlyList<FixtureOffer>)Array.AsReadOnly(
                group
                    .OrderBy(offer => offer.AcquiredAtUtc)
                    .ThenBy(offer => offer.OfferId, StringComparer.Ordinal)
                    .Take(maximumOffersPerSelection)
                    .ToArray()),
            StringComparer.Ordinal);
    }

    public IReadOnlyList<FixtureOffer> FindOffersForFixtureCase(string fixtureCaseId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fixtureCaseId);

        return _offersByFixtureCase.TryGetValue(fixtureCaseId, out var offers)
            ? offers
            : Array.Empty<FixtureOffer>();
    }

    private static FixtureOffer Validate(FixtureOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentException.ThrowIfNullOrWhiteSpace(offer.FixtureCaseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(offer.OfferId);
        ArgumentException.ThrowIfNullOrWhiteSpace(offer.Collection);
        ArgumentException.ThrowIfNullOrWhiteSpace(offer.SourceIdentifier);
        ArgumentNullException.ThrowIfNull(offer.SpatialContext);
        ArgumentNullException.ThrowIfNull(offer.SimulatedQuote);
        ArgumentException.ThrowIfNullOrWhiteSpace(offer.FixtureOutcomeId);

        if (!IsValidBoundingBox(offer.SpatialContext))
        {
            throw new ArgumentException("The fixture offer has an invalid WGS84 bounding box.", nameof(offer));
        }

        return offer;
    }

    private static bool IsValidBoundingBox(OfferSpatialContext context) =>
        double.IsFinite(context.MinimumLongitude) &&
        double.IsFinite(context.MinimumLatitude) &&
        double.IsFinite(context.MaximumLongitude) &&
        double.IsFinite(context.MaximumLatitude) &&
        context.MinimumLongitude is >= -180 and <= 180 &&
        context.MaximumLongitude is >= -180 and <= 180 &&
        context.MinimumLatitude is >= -90 and <= 90 &&
        context.MaximumLatitude is >= -90 and <= 90 &&
        context.MinimumLongitude <= context.MaximumLongitude &&
        context.MinimumLatitude <= context.MaximumLatitude;
}
