using DarkVessels.Infrastructure.Offers;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.IntegrationTests.Selections;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.IntegrationTests.Offers;

public sealed class FixtureOfferCatalogTests
{
    [Fact]
    public void Discover_WhenPersistedSelectionSemanticallyMatchesFixtureCase_ReturnsItsOrderedOffers()
    {
        var catalog = FixtureOfferCatalog.LoadEmbedded();
        var selection = CreateSelection(
            "selection-valid-both",
            reversePolygonOrientation: true,
            requestedCollections: ["sentinel-2", "sentinel-1"]);

        var result = catalog.Discover(selection);

        Assert.True(result.MatchedFixtureCase);
        Assert.Equal(["offer-fixture-s1-002", "offer-fixture-s2-001"], result.Offers.Select(offer => offer.OfferId));
        Assert.Equal("sentinel-1", result.Offers[0].Collection);
        Assert.Equal(10.02d, result.Offers[0].SpatialContext.MinimumLongitude);
    }

    [Fact]
    public void Discover_WhenFixtureOfferIsSelected_ReturnsItsServerTrustedQuoteAndFixtureOutcome()
    {
        var catalog = FixtureOfferCatalog.LoadEmbedded();
        var selection = CreateSelection("selection-valid-both");

        var offer = Assert.Single(
            catalog.Discover(selection).Offers,
            candidate => candidate.OfferId == "offer-fixture-s1-002");

        Assert.Equal("DKK", offer.SimulatedQuote.Currency);
        Assert.Equal(1250m, offer.SimulatedQuote.Amount);
        Assert.Equal("Simulated quote — no payment is taken", offer.SimulatedQuote.Label);
        Assert.Equal("outcome-success-s1", offer.FixtureOutcomeId);
    }

    [Fact]
    public void Discover_WhenPersistedSelectionSemanticallyMatchesNoOfferFixtureCase_ReturnsAnEmptySet()
    {
        var catalog = FixtureOfferCatalog.LoadEmbedded();
        var selection = CreateSelection("selection-no-offer");

        var result = catalog.Discover(selection);

        Assert.True(result.MatchedFixtureCase);
        Assert.Empty(result.Offers);
    }

    [Fact]
    public void Discover_WhenSelectionSourceModeIsNotFixture_ReturnsAnEmptySetWithoutFallback()
    {
        var catalog = FixtureOfferCatalog.LoadEmbedded();
        var selection = CreateSelection("selection-valid-s1");
        selection.SourceMode = "live";

        var result = catalog.Discover(selection);

        Assert.False(result.MatchedFixtureCase);
        Assert.Empty(result.Offers);
    }

    [Fact]
    public void Discover_WhenRequestedCollectionSetDoesNotMatchFixtureCase_ReturnsAnEmptySet()
    {
        var catalog = FixtureOfferCatalog.LoadEmbedded();
        var selection = CreateSelection("selection-valid-s1", requestedCollections: ["sentinel-2"]);

        var result = catalog.Discover(selection);

        Assert.False(result.MatchedFixtureCase);
        Assert.Empty(result.Offers);
    }

    [Fact]
    public void Discover_WhenPersistedSelectionRepeatsARequestedCollection_ReturnsAnEmptyUnmatchedResult()
    {
        var catalog = FixtureOfferCatalog.LoadEmbedded();
        var selection = CreateSelection("selection-valid-s1", requestedCollections: ["sentinel-1", "sentinel-1"]);

        var result = catalog.Discover(selection);

        Assert.False(result.MatchedFixtureCase);
        Assert.Empty(result.Offers);
    }

    [Fact]
    public void Discover_WhenAoiDoesNotUseWgs84Srid_ReturnsAnEmptySet()
    {
        var catalog = FixtureOfferCatalog.LoadEmbedded();
        var selection = CreateSelection("selection-valid-s1");
        selection.AreaOfInterest.SRID = 3857;

        var result = catalog.Discover(selection);

        Assert.False(result.MatchedFixtureCase);
        Assert.Empty(result.Offers);
    }

    [Fact]
    public void Discover_WhenDateRangeDoesNotMatchFixtureCase_ReturnsAnEmptyUnmatchedResult()
    {
        var catalog = FixtureOfferCatalog.LoadEmbedded();
        var selection = CreateSelection("selection-valid-s1");
        selection.EndDate = selection.EndDate.AddDays(-1);

        var result = catalog.Discover(selection);

        Assert.False(result.MatchedFixtureCase);
        Assert.Empty(result.Offers);
    }

    [Fact]
    public void Discover_WhenOnlyPersistedIdentityAndOwnershipDiffer_ReturnsTheSameFixtureOffers()
    {
        var catalog = FixtureOfferCatalog.LoadEmbedded();
        var firstSelection = CreateSelection("selection-valid-s1");
        var secondSelection = CreateSelection("selection-valid-s1");
        secondSelection.Id = Guid.NewGuid();
        secondSelection.OwnerUserId = "another-buyer";
        secondSelection.OrganisationId = "another-organisation";

        var firstResult = catalog.Discover(firstSelection);
        var secondResult = catalog.Discover(secondSelection);

        Assert.True(firstResult.MatchedFixtureCase);
        Assert.True(secondResult.MatchedFixtureCase);
        Assert.Equal(
            firstResult.Offers.Select(offer => offer.OfferId),
            secondResult.Offers.Select(offer => offer.OfferId));
    }

    private static PersistedDataSelection CreateSelection(
        string fixtureCaseId,
        bool reversePolygonOrientation = false,
        string[]? requestedCollections = null)
    {
        var polygonInput = SpatialFixtureLoader.LoadStructuralPolygon(fixtureCaseId);
        var dates = SpatialFixtureLoader.LoadDates(fixtureCaseId);
        var coordinates = polygonInput.Positions
            .Select(position => new Coordinate(position.Longitude, position.Latitude))
            .ToArray();
        if (reversePolygonOrientation)
        {
            Array.Reverse(coordinates);
        }

        return new PersistedDataSelection
        {
            Id = Guid.NewGuid(),
            OwnerUserId = "buyer-a",
            OrganisationId = "org-alpha",
            SourceMode = "fixture",
            StartDate = dates.StartDate,
            EndDate = dates.EndDate,
            RequestedCollections = requestedCollections
                ?? SpatialFixtureLoader.LoadRequestedCollections(fixtureCaseId).Values.ToArray(),
            AreaOfInterest = new GeometryFactory(new PrecisionModel(), srid: 4326).CreatePolygon(coordinates)
        };
    }
}
