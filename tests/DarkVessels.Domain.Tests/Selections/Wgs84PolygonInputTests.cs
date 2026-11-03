using DarkVessels.Domain.Selections;

namespace DarkVessels.Domain.Tests.Selections;

public sealed class Wgs84PolygonInputTests
{
    [Fact]
    public void TryCreate_WhenNoRingIsProvided_ReturnsAoiFieldError()
    {
        var result = Wgs84PolygonInput.TryCreate(null);

        AssertInvalid(result, "aoi_required");
    }

    [Fact]
    public void TryCreate_WhenFixtureExteriorRingIsStructurallyValid_AcceptsAndPreservesPositions()
    {
        var fixtureRing = SelectionFixtureLoader.LoadExteriorRing("selection-valid-s1");

        var result = Wgs84PolygonInput.TryCreate(fixtureRing);

        Assert.True(result.IsValid);
        var polygon = Assert.IsType<Wgs84PolygonInput>(result.Value);
        Assert.Null(result.Error);
        Assert.Equal(fixtureRing, polygon.Positions);
        Assert.Equal(new Wgs84Position(Longitude: 10, Latitude: 56), polygon.Positions[0]);
    }

    [Fact]
    public void TryCreate_WhenRingHasFewerThanFourPositions_ReturnsAoiFieldError()
    {
        var result = Wgs84PolygonInput.TryCreate(
        [
            new(Longitude: 10, Latitude: 56),
            new(Longitude: 10.01, Latitude: 56),
            new(Longitude: 10, Latitude: 56)
        ]);

        AssertInvalid(result, "polygon_too_few_positions");
    }

    [Fact]
    public void TryCreate_WhenRingIsNotClosed_ReturnsAoiFieldError()
    {
        var result = Wgs84PolygonInput.TryCreate(
        [
            new(Longitude: 10, Latitude: 56),
            new(Longitude: 10.01, Latitude: 56),
            new(Longitude: 10.01, Latitude: 56.01),
            new(Longitude: 10, Latitude: 56.01)
        ]);

        AssertInvalid(result, "polygon_not_closed");
    }

    [Theory]
    [MemberData(nameof(NonFiniteCoordinates))]
    public void TryCreate_WhenAnyCoordinateIsNotFinite_ReturnsAoiFieldError(
        double longitude,
        double latitude)
    {
        var result = Wgs84PolygonInput.TryCreate(CreateClosedRingWithSecondPosition(longitude, latitude));

        AssertInvalid(result, "coordinate_not_finite");
    }

    [Theory]
    [InlineData(180.000001, 56)]
    [InlineData(10, 90.000001)]
    [InlineData(-180.000001, 56)]
    [InlineData(10, -90.000001)]
    public void TryCreate_WhenAnyCoordinateIsOutsideWgs84Bounds_ReturnsAoiFieldError(
        double longitude,
        double latitude)
    {
        var result = Wgs84PolygonInput.TryCreate(CreateClosedRingWithSecondPosition(longitude, latitude));

        AssertInvalid(result, "coordinate_out_of_bounds");
    }

    [Fact]
    public void TryCreate_WhenCoordinatesAreAtWgs84InclusiveBounds_AcceptsTheRing()
    {
        var result = Wgs84PolygonInput.TryCreate(
        [
            new(Longitude: -180, Latitude: -90),
            new(Longitude: 180, Latitude: -90),
            new(Longitude: 180, Latitude: 90),
            new(Longitude: -180, Latitude: 90),
            new(Longitude: -180, Latitude: -90)
        ]);

        Assert.True(result.IsValid);
        Assert.NotNull(result.Value);
        Assert.Null(result.Error);
    }

    [Fact]
    public void TryCreate_WhenRingHasFewerThanThreeDistinctNonClosingVertices_ReturnsAoiFieldError()
    {
        var result = Wgs84PolygonInput.TryCreate(
        [
            new(Longitude: 10, Latitude: 56),
            new(Longitude: 10.01, Latitude: 56),
            new(Longitude: 10, Latitude: 56),
            new(Longitude: 10, Latitude: 56)
        ]);

        AssertInvalid(result, "polygon_insufficient_distinct_vertices");
    }

    [Fact]
    public void TryCreate_WhenCallerMutatesSourcePositions_AcceptedInputDoesNotChange()
    {
        var sourcePositions = new List<Wgs84Position>(SelectionFixtureLoader.LoadExteriorRing("selection-valid-s1"));
        var result = Wgs84PolygonInput.TryCreate(sourcePositions);

        sourcePositions[0] = new Wgs84Position(Longitude: 0, Latitude: 0);

        var polygon = Assert.IsType<Wgs84PolygonInput>(result.Value);
        Assert.Equal(new Wgs84Position(Longitude: 10, Latitude: 56), polygon.Positions[0]);
    }

    public static IEnumerable<object[]> NonFiniteCoordinates()
    {
        yield return [double.NaN, 56d];
        yield return [10d, double.NaN];
        yield return [double.PositiveInfinity, 56d];
        yield return [10d, double.NegativeInfinity];
    }

    private static IReadOnlyList<Wgs84Position> CreateClosedRingWithSecondPosition(
        double longitude,
        double latitude) =>
    [
        new(Longitude: 10, Latitude: 56),
        new(Longitude: longitude, Latitude: latitude),
        new(Longitude: 10.01, Latitude: 56.01),
        new(Longitude: 10, Latitude: 56.01),
        new(Longitude: 10, Latitude: 56)
    ];

    private static void AssertInvalid(PolygonInputCreationResult result, string expectedCode)
    {
        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        var error = Assert.IsType<PolygonInputValidationError>(result.Error);
        Assert.Equal("aoi", error.Field);
        Assert.Equal(expectedCode, error.Code);
    }
}
