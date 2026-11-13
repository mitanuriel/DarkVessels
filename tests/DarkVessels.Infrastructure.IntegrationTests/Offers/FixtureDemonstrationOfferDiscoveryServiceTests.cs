using DarkVessels.Domain.Selections;
using DarkVessels.Infrastructure.IntegrationTests.Selections;
using DarkVessels.Infrastructure.Offers;
using DarkVessels.Infrastructure.Persistence;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.IntegrationTests.Offers;

public sealed class FixtureDemonstrationOfferDiscoveryServiceTests
{
    [Fact]
    public void Discover_WhenValidUnmatchedFixtureRequestHasOneCollection_ReturnsStableSelectionBoundOption()
    {
        var service = CreateService();
        var selection = CreateSelection("selection-valid-s1");
        selection.Id = Guid.Parse("1f7b0e24-9bb4-41f0-b3ce-4a833fdcd38c");
        selection.StartDate = new DateOnly(2026, 9, 27);
        selection.EndDate = new DateOnly(2026, 10, 27);

        var first = service.Discover(selection);
        var second = service.Discover(selection);

        Assert.True(first.MatchedFixtureCase);
        var offer = Assert.Single(first.Offers);
        Assert.Equal("offer-fixture-demonstration-1f7b0e249bb441f0b3ce4a833fdcd38c-s1", offer.OfferId);
        Assert.Equal("fixture-demonstration-1f7b0e249bb441f0b3ce4a833fdcd38c-s1", offer.SourceIdentifier);
        Assert.Equal("sentinel-1", offer.Collection);
        Assert.Equal(new DateTimeOffset(2026, 10, 12, 5, 43, 21, TimeSpan.Zero), offer.AcquiredAtUtc);
        Assert.Equal("DKK", offer.SimulatedQuote.Currency);
        Assert.Equal(1250m, offer.SimulatedQuote.Amount);
        Assert.Equal("outcome-no-data", offer.FixtureOutcomeId);
        Assert.Equal(10d, offer.SpatialContext.MinimumLongitude);
        Assert.Equal(56.01d, offer.SpatialContext.MaximumLatitude);
        Assert.Equal(first.Offers, second.Offers);
    }

    [Fact]
    public void Discover_WhenValidUnmatchedFixtureRequestHasTwoCollections_ReturnsOneOptionPerCollection()
    {
        var service = CreateService();
        var selection = CreateSelection(
            "selection-valid-s1",
            requestedCollections: ["sentinel-2", "sentinel-1"]);
        selection.StartDate = new DateOnly(2026, 9, 27);
        selection.EndDate = new DateOnly(2026, 10, 27);

        var result = service.Discover(selection);

        Assert.Equal(["sentinel-1", "sentinel-2"], result.Offers.Select(offer => offer.Collection));
        Assert.Equal([1250m, 1100m], result.Offers.Select(offer => offer.SimulatedQuote.Amount));
    }

    [Fact]
    public void Discover_WhenExactNoOfferFixtureMatches_PreservesItsNoDataResult()
    {
        var service = CreateService();

        var result = service.Discover(CreateSelection("selection-no-offer"));

        Assert.True(result.MatchedFixtureCase);
        Assert.Empty(result.Offers);
    }

    [Theory]
    [InlineData("live", "2026-09-27", "2026-10-27")]
    [InlineData("fixture", "2026-09-27", "2026-10-28")]
    public void Discover_WhenUnmatchedSelectionIsNotEligible_DoesNotCreateDemonstrationOptions(
        string sourceMode,
        string startDate,
        string endDate)
    {
        var service = CreateService();
        var selection = CreateSelection("selection-valid-s1");
        selection.SourceMode = sourceMode;
        selection.StartDate = DateOnly.Parse(startDate);
        selection.EndDate = DateOnly.Parse(endDate);

        var result = service.Discover(selection);

        Assert.False(result.MatchedFixtureCase);
        Assert.Empty(result.Offers);
    }

    private static FixtureDemonstrationOfferDiscoveryService CreateService() => new(
        FixtureOfferCatalog.LoadEmbedded(),
        new DateRangeLimit(31),
        new AllowedCollections(["sentinel-1", "sentinel-2"]));

    private static PersistedDataSelection CreateSelection(
        string fixtureCaseId,
        string[]? requestedCollections = null)
    {
        var polygonInput = SpatialFixtureLoader.LoadStructuralPolygon(fixtureCaseId);
        var dates = SpatialFixtureLoader.LoadDates(fixtureCaseId);
        var coordinates = polygonInput.Positions
            .Select(position => new Coordinate(position.Longitude, position.Latitude))
            .ToArray();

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
            AreaOfInterest = new GeometryFactory(new PrecisionModel(), srid: 4326)
                .CreatePolygon(coordinates)
        };
    }
}
