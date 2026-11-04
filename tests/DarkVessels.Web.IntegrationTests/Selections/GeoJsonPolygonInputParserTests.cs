using DarkVessels.Domain.Selections;
using DarkVessels.Web.Selections;

namespace DarkVessels.Web.IntegrationTests.Selections;

public sealed class GeoJsonPolygonInputParserTests
{
    private readonly GeoJsonPolygonInputParser _parser = new();

    [Fact]
    public void TryParse_WhenApprovedFixturePolygonIsProvided_ReturnsStructuralWgs84Input()
    {
        var result = _parser.TryParse(WebSelectionFixtureLoader.LoadGeometry("selection-valid-s1"));

        var polygon = Assert.IsType<Wgs84PolygonInput>(result.Value);
        Assert.True(result.IsValid);
        Assert.Null(result.Error);
        Assert.Equal(new Wgs84Position(Longitude: 10, Latitude: 56), polygon.Positions[0]);
        Assert.Equal(polygon.Positions[0], polygon.Positions[^1]);
    }

    [Fact]
    public void TryParse_WhenNoGeoJsonIsProvided_ReturnsAoiFieldError()
    {
        var result = _parser.TryParse(null);

        AssertInvalid(result, "aoi_required");
    }

    [Theory]
    [InlineData("{\"type\":\"MultiPolygon\",\"coordinates\":[]}")]
    [InlineData("{\"type\":\"Polygon\",\"coordinates\":[[[10,56],[10.01,56],[10.01,56.01],[10,56.01],[10,56]],[[10.002,56.002],[10.003,56.002],[10.002,56.003],[10.002,56.002]]]}")]
    public void TryParse_WhenShapeIsNotOneExteriorPolygon_ReturnsAoiFieldError(string geoJson)
    {
        var result = _parser.TryParse(geoJson);

        AssertInvalid(result, "aoi_unsupported_shape");
    }

    [Theory]
    [InlineData("not-json")]
    [InlineData("{\"type\":\"Polygon\",\"coordinates\":[[[10,56],[10.01,56],[10.01,56.01],[10,56.01],[10,\"not-a-number\"]]]}")]
    public void TryParse_WhenGeoJsonCannotSupplyTwoNumericCoordinates_ReturnsAoiFieldError(string geoJson)
    {
        var result = _parser.TryParse(geoJson);

        AssertInvalid(result, "aoi_invalid_geojson");
    }

    [Fact]
    public void TryParse_WhenPolygonRingIsStructurallyInvalid_ReturnsDomainValidationError()
    {
        var result = _parser.TryParse(
            "{\"type\":\"Polygon\",\"coordinates\":[[[10,56],[10.01,56],[10.01,56.01],[10,56.01]]]}");

        AssertInvalid(result, "polygon_not_closed");
    }

    private static void AssertInvalid(GeoJsonPolygonParseResult result, string expectedCode)
    {
        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        var error = Assert.IsType<PolygonInputValidationError>(result.Error);
        Assert.Equal("aoi", error.Field);
        Assert.Equal(expectedCode, error.Code);
    }
}
