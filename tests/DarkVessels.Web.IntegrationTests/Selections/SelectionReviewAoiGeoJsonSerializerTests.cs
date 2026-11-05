using System.Text.Json;
using DarkVessels.Web.Selections;
using NetTopologySuite.Geometries;

namespace DarkVessels.Web.IntegrationTests.Selections;

public sealed class SelectionReviewAoiGeoJsonSerializerTests
{
    private readonly SelectionReviewAoiGeoJsonSerializer _serializer = new();

    [Fact]
    public void TrySerialize_WhenStoredPolygonIsWgs84ExteriorRing_ReturnsBareClosedGeoJsonPolygon()
    {
        var result = _serializer.TrySerialize(CreatePolygon());

        var geoJson = Assert.IsType<string>(result.GeoJson);
        using var document = JsonDocument.Parse(geoJson);
        var ring = document.RootElement.GetProperty("coordinates")[0];

        Assert.True(result.IsRenderable);
        Assert.Null(result.ErrorCode);
        Assert.Equal("Polygon", document.RootElement.GetProperty("type").GetString());
        Assert.Equal(5, ring.GetArrayLength());
        Assert.Equal(10d, ring[0][0].GetDouble());
        Assert.Equal(56d, ring[0][1].GetDouble());
        Assert.Equal(ring[0][0].GetDouble(), ring[4][0].GetDouble());
        Assert.Equal(ring[0][1].GetDouble(), ring[4][1].GetDouble());
    }

    [Fact]
    public void TrySerialize_WhenStoredPolygonHasUnsupportedSpatialReference_ReturnsSafeUnavailableResult()
    {
        var result = _serializer.TrySerialize(CreatePolygon(srid: 3857));

        Assert.False(result.IsRenderable);
        Assert.Null(result.GeoJson);
        Assert.Equal("stored_aoi_not_renderable", result.ErrorCode);
    }

    [Fact]
    public void TrySerialize_WhenStoredPolygonHasAnInteriorRing_ReturnsSafeUnavailableResult()
    {
        var geometryFactory = new GeometryFactory(new PrecisionModel(), srid: 4326);
        var shell = geometryFactory.CreateLinearRing(
        [
            new Coordinate(10, 56),
            new Coordinate(10.01, 56),
            new Coordinate(10.01, 56.01),
            new Coordinate(10, 56.01),
            new Coordinate(10, 56)
        ]);
        var hole = geometryFactory.CreateLinearRing(
        [
            new Coordinate(10.002, 56.002),
            new Coordinate(10.003, 56.002),
            new Coordinate(10.002, 56.003),
            new Coordinate(10.002, 56.002)
        ]);

        var result = _serializer.TrySerialize(geometryFactory.CreatePolygon(shell, [hole]));

        Assert.False(result.IsRenderable);
        Assert.Null(result.GeoJson);
        Assert.Equal("stored_aoi_not_renderable", result.ErrorCode);
    }

    [Fact]
    public void TrySerialize_WhenStoredPolygonSelfIntersects_ReturnsSafeUnavailableResult()
    {
        var geometryFactory = new GeometryFactory(new PrecisionModel(), srid: 4326);
        var selfIntersectingPolygon = geometryFactory.CreatePolygon(
        [
            new Coordinate(10, 56),
            new Coordinate(10.01, 56.01),
            new Coordinate(10.01, 56),
            new Coordinate(10, 56.01),
            new Coordinate(10, 56)
        ]);

        var result = _serializer.TrySerialize(selfIntersectingPolygon);

        Assert.False(result.IsRenderable);
        Assert.Null(result.GeoJson);
        Assert.Equal("stored_aoi_not_renderable", result.ErrorCode);
    }

    private static Polygon CreatePolygon(int srid = 4326)
    {
        var geometryFactory = new GeometryFactory(new PrecisionModel(), srid);
        return geometryFactory.CreatePolygon(
        [
            new Coordinate(10, 56),
            new Coordinate(10.01, 56),
            new Coordinate(10.01, 56.01),
            new Coordinate(10, 56.01),
            new Coordinate(10, 56)
        ]);
    }
}
