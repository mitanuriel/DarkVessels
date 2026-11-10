using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Offers;
using System.Text.Json;

namespace DarkVessels.Domain.Tests.Offers;

public sealed class FixtureOfferProviderTests
{
    [Fact]
    public void FindOffersForFixtureCase_WhenSameFixtureCaseIsRequested_ReturnsTheSameOrderedOffersWithSafeSpatialContext()
    {
        var provider = new FixtureOfferProvider(LoadFixtureOffers(), maximumOffersPerSelection: 5);

        var firstLookup = provider.FindOffersForFixtureCase("selection-valid-both");
        var secondLookup = provider.FindOffersForFixtureCase("selection-valid-both");

        Assert.Equal(["offer-fixture-s1-002", "offer-fixture-s2-001"], firstLookup.Select(offer => offer.OfferId));
        Assert.Equal(firstLookup, secondLookup);
        Assert.Equal("sentinel-1", firstLookup[0].Collection);
        Assert.Equal(10.02d, firstLookup[0].SpatialContext.MinimumLongitude);
        Assert.Equal(56.01d, firstLookup[0].SpatialContext.MaximumLatitude);
    }

    [Fact]
    public void FindOffersForFixtureCase_WhenMoreOffersExistThanConfiguredLimit_ReturnsAnOrderedBoundedSet()
    {
        var spatialContext = new OfferSpatialContext(10, 56, 10.01, 56.01);
        var provider = new FixtureOfferProvider(
        [
            new FixtureOffer("fixture-case", "offer-late", "sentinel-2", new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero), "fixture-s2", spatialContext, CreateSimulatedQuote(), "outcome-success-s1"),
            new FixtureOffer("fixture-case", "offer-early-b", "sentinel-1", new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero), "fixture-s1-b", spatialContext, CreateSimulatedQuote(), "outcome-success-s1"),
            new FixtureOffer("fixture-case", "offer-early-a", "sentinel-1", new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero), "fixture-s1-a", spatialContext, CreateSimulatedQuote(), "outcome-success-s1")
        ],
        maximumOffersPerSelection: 2);

        var offers = provider.FindOffersForFixtureCase("fixture-case");

        Assert.Equal(["offer-early-a", "offer-early-b"], offers.Select(offer => offer.OfferId));
    }

    [Fact]
    public void FindOffersForFixtureCase_WhenFixtureCaseIsUnmapped_ReturnsAnEmptySet()
    {
        var provider = new FixtureOfferProvider(LoadFixtureOffers(), maximumOffersPerSelection: 5);

        var offers = provider.FindOffersForFixtureCase("fixture-case-without-offers");

        Assert.Empty(offers);
    }

    [Fact]
    public void FindOffersForFixtureCase_ReturnsAReadOnlyOfferSnapshot()
    {
        var offer = CreateOffer("fixture-case", "offer-001");
        var provider = new FixtureOfferProvider([offer], maximumOffersPerSelection: 5);

        var offers = provider.FindOffersForFixtureCase("fixture-case");
        var mutableOffers = Assert.IsAssignableFrom<IList<FixtureOffer>>(offers);

        Assert.Throws<NotSupportedException>(() => mutableOffers[0] = offer with { OfferId = "mutated" });
        Assert.Equal("offer-001", Assert.Single(provider.FindOffersForFixtureCase("fixture-case")).OfferId);
    }

    [Fact]
    public void Constructor_WhenFixtureCaseContainsDuplicateOfferIdentifiers_RejectsTheCatalog()
    {
        var first = CreateOffer("fixture-case", "offer-duplicate");
        var duplicate = first with { SourceIdentifier = "fixture-s1-duplicate" };

        var exception = Assert.Throws<ArgumentException>(
            () => new FixtureOfferProvider([first, duplicate], maximumOffersPerSelection: 5));

        Assert.Contains("duplicate", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WhenMaximumOffersPerSelectionIsNotPositive_RejectsTheCatalog(int maximumOffersPerSelection)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new FixtureOfferProvider([CreateOffer("fixture-case", "offer-001")], maximumOffersPerSelection));

        Assert.Equal("maximumOffersPerSelection", exception.ParamName);
    }

    [Fact]
    public void Constructor_WhenOfferSpatialContextIsNotFinite_RejectsTheCatalog()
    {
        var invalidOffer = CreateOffer("fixture-case", "offer-001") with
        {
            SpatialContext = new OfferSpatialContext(double.NaN, 56, 10.01, 56.01)
        };

        var exception = Assert.Throws<ArgumentException>(
            () => new FixtureOfferProvider([invalidOffer], maximumOffersPerSelection: 5));

        Assert.Contains("bounding box", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static IReadOnlyList<FixtureOffer> LoadFixtureOffers()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "offers.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));

        return document.RootElement
            .GetProperty("offerSets")
            .EnumerateArray()
            .SelectMany(offerSet =>
            {
                var selectionId = offerSet.GetProperty("selectionId").GetString()!;

                return offerSet
                    .GetProperty("offers")
                    .EnumerateArray()
                    .Select(offer => new FixtureOffer(
                        FixtureCaseId: selectionId,
                        OfferId: offer.GetProperty("id").GetString()!,
                        Collection: offer.GetProperty("collection").GetString()!,
                        AcquiredAtUtc: offer.GetProperty("acquiredAtUtc").GetDateTimeOffset(),
                        SourceIdentifier: offer.GetProperty("sourceIdentifier").GetString()!,
                        SpatialContext: ReadSpatialContext(offer),
                        SimulatedQuote: ReadSimulatedQuote(offer),
                        FixtureOutcomeId: offer.GetProperty("outcomeId").GetString()!));
            })
            .ToArray();
    }

    private static OfferSpatialContext ReadSpatialContext(JsonElement offer)
    {
        var boundingBox = offer
            .GetProperty("spatialContext")
            .GetProperty("bbox")
            .EnumerateArray()
            .Select(value => value.GetDouble())
            .ToArray();

        return new OfferSpatialContext(
            MinimumLongitude: boundingBox[0],
            MinimumLatitude: boundingBox[1],
            MaximumLongitude: boundingBox[2],
            MaximumLatitude: boundingBox[3]);
    }

    private static SimulatedQuote ReadSimulatedQuote(JsonElement offer)
    {
        var quote = offer.GetProperty("simulatedQuote");
        return new SimulatedQuote(
            Currency: quote.GetProperty("currency").GetString()!,
            Amount: quote.GetProperty("amount").GetDecimal(),
            Label: quote.GetProperty("label").GetString()!);
    }

    private static FixtureOffer CreateOffer(string fixtureCaseId, string offerId) => new(
        FixtureCaseId: fixtureCaseId,
        OfferId: offerId,
        Collection: "sentinel-1",
        AcquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
        SourceIdentifier: "fixture-s1",
        SpatialContext: new OfferSpatialContext(10, 56, 10.01, 56.01),
        SimulatedQuote: CreateSimulatedQuote(),
        FixtureOutcomeId: "outcome-success-s1");

    private static SimulatedQuote CreateSimulatedQuote() => new(
        Currency: "DKK",
        Amount: 1250m,
        Label: "Simulated quote — no payment is taken");
}
