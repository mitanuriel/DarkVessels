using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Offers;
using DarkVessels.Domain.Selections;
using DarkVessels.Infrastructure.Persistence;

namespace DarkVessels.Infrastructure.Offers;

/// <summary>
/// Preserves the exact versioned fixture cases, then supplies one server-trusted
/// demonstration option per requested collection for another valid fixture-mode
/// selection. It never contacts a live provider and never trusts quote or
/// outcome data from the browser.
/// </summary>
public sealed class FixtureDemonstrationOfferDiscoveryService : IDataSelectionOfferDiscoveryService
{
    private const string FixtureSourceMode = "fixture";
    private const string DemonstrationFixtureCaseId = "selection-demonstration";
    private const string DemonstrationOutcomeId = "outcome-no-data";
    private readonly AllowedCollections _allowedCollections;
    private readonly DateRangeLimit _dateRangeLimit;
    private readonly IDataSelectionOfferDiscoveryService _exactFixtureCatalog;

    public FixtureDemonstrationOfferDiscoveryService(
        IDataSelectionOfferDiscoveryService exactFixtureCatalog,
        DateRangeLimit dateRangeLimit,
        AllowedCollections allowedCollections)
    {
        ArgumentNullException.ThrowIfNull(exactFixtureCatalog);
        ArgumentNullException.ThrowIfNull(dateRangeLimit);
        ArgumentNullException.ThrowIfNull(allowedCollections);

        _exactFixtureCatalog = exactFixtureCatalog;
        _dateRangeLimit = dateRangeLimit;
        _allowedCollections = allowedCollections;
    }

    public FixtureOfferSearchResult Discover(PersistedDataSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);

        var exactResult = _exactFixtureCatalog.Discover(selection);
        if (exactResult.MatchedFixtureCase)
        {
            return exactResult;
        }

        if (!CanCreateDemonstrationOffers(selection))
        {
            return exactResult;
        }

        var spatialContext = CreateSpatialContext(selection);
        var acquiredDate = selection.StartDate.AddDays(
            (selection.EndDate.DayNumber - selection.StartDate.DayNumber) / 2);
        var offers = selection.RequestedCollections
            .OrderBy(collection => collection, StringComparer.Ordinal)
            .Select(collection => CreateDemonstrationOffer(
                selection.Id,
                collection,
                acquiredDate,
                spatialContext))
            .ToArray();

        return new FixtureOfferSearchResult(
            MatchedFixtureCase: true,
            Offers: Array.AsReadOnly(offers));
    }

    private bool CanCreateDemonstrationOffers(PersistedDataSelection selection)
    {
        if (!string.Equals(selection.SourceMode, FixtureSourceMode, StringComparison.Ordinal) ||
            selection.AreaOfInterest is null ||
            selection.AreaOfInterest.SRID != 4326 ||
            selection.AreaOfInterest.IsEmpty ||
            !selection.AreaOfInterest.IsValid ||
            !HasValidWgs84Envelope(selection))
        {
            return false;
        }

        var dateRange = DateRange.TryCreate(selection.StartDate, selection.EndDate, _dateRangeLimit);
        var collections = RequestedCollections.TryCreate(
            selection.RequestedCollections,
            _allowedCollections);

        return dateRange.IsValid && collections.IsValid;
    }

    private static OfferSpatialContext CreateSpatialContext(PersistedDataSelection selection)
    {
        var envelope = selection.AreaOfInterest.EnvelopeInternal;
        return new OfferSpatialContext(
            envelope.MinX,
            envelope.MinY,
            envelope.MaxX,
            envelope.MaxY);
    }

    private static bool HasValidWgs84Envelope(PersistedDataSelection selection)
    {
        var envelope = selection.AreaOfInterest.EnvelopeInternal;
        return !envelope.IsNull &&
            double.IsFinite(envelope.MinX) &&
            double.IsFinite(envelope.MinY) &&
            double.IsFinite(envelope.MaxX) &&
            double.IsFinite(envelope.MaxY) &&
            envelope.MinX is >= -180 and <= 180 &&
            envelope.MaxX is >= -180 and <= 180 &&
            envelope.MinY is >= -90 and <= 90 &&
            envelope.MaxY is >= -90 and <= 90;
    }

    private static FixtureOffer CreateDemonstrationOffer(
        Guid selectionId,
        string collection,
        DateOnly acquiredDate,
        OfferSpatialContext spatialContext)
    {
        var collectionSuffix = collection switch
        {
            "sentinel-1" => "s1",
            "sentinel-2" => "s2",
            _ => throw new InvalidOperationException(
                $"Unsupported trusted fixture collection '{collection}'.")
        };
        var amount = string.Equals(collection, "sentinel-1", StringComparison.Ordinal)
            ? 1250m
            : 1100m;
        var acquisitionTime = string.Equals(collection, "sentinel-1", StringComparison.Ordinal)
            ? new TimeOnly(5, 43, 21)
            : new TimeOnly(10, 15);

        return new FixtureOffer(
            FixtureCaseId: DemonstrationFixtureCaseId,
            OfferId: $"offer-fixture-demonstration-{selectionId:N}-{collectionSuffix}",
            Collection: collection,
            AcquiredAtUtc: new DateTimeOffset(
                acquiredDate.ToDateTime(acquisitionTime, DateTimeKind.Utc)),
            SourceIdentifier: $"fixture-demonstration-{selectionId:N}-{collectionSuffix}",
            SpatialContext: spatialContext,
            SimulatedQuote: new SimulatedQuote(
                Currency: "DKK",
                Amount: amount,
                Label: "Simulated quote — no payment is taken"),
            FixtureOutcomeId: DemonstrationOutcomeId);
    }
}
