using System.Text.Json;
using NetTopologySuite.Geometries;

namespace DarkVessels.Web.Selections;

/// <summary>
/// Produces the deliberately narrow GeoJSON document required by the read-only
/// selection-review map. It never exposes a persisted entity or ownership data.
/// </summary>
public sealed class SelectionReviewAoiGeoJsonSerializer
{
    public SelectionReviewAoiGeoJsonSerializationResult TrySerialize(Polygon polygon)
    {
        ArgumentNullException.ThrowIfNull(polygon);

        var ring = polygon.ExteriorRing?.Coordinates;
        if (polygon.SRID != 4326 || polygon.IsEmpty || !polygon.IsValid || polygon.NumInteriorRings != 0 ||
            ring is null || ring.Length < 4 ||
            !ring[0].Equals2D(ring[^1]) ||
            !HasThreeDistinctVertices(ring) ||
            ring.Any(coordinate =>
                !double.IsFinite(coordinate.X) ||
                !double.IsFinite(coordinate.Y) ||
                coordinate.X is < -180 or > 180 ||
                coordinate.Y is < -90 or > 90))
        {
            return SelectionReviewAoiGeoJsonSerializationResult.Unavailable();
        }

        var coordinates = ring
            .Select(coordinate => new[] { coordinate.X, coordinate.Y })
            .ToArray();
        var geoJson = JsonSerializer.Serialize(new
        {
            type = "Polygon",
            coordinates = new[] { coordinates }
        });

        return SelectionReviewAoiGeoJsonSerializationResult.Renderable(geoJson);
    }

    private static bool HasThreeDistinctVertices(Coordinate[] ring) =>
        ring.Take(ring.Length - 1)
            .Select(coordinate => (coordinate.X, coordinate.Y))
            .Distinct()
            .Count() >= 3;
}

public sealed record SelectionReviewAoiGeoJsonSerializationResult(
    string? GeoJson,
    string? ErrorCode)
{
    public bool IsRenderable => GeoJson is not null;

    public static SelectionReviewAoiGeoJsonSerializationResult Renderable(string geoJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(geoJson);
        return new(geoJson, null);
    }

    public static SelectionReviewAoiGeoJsonSerializationResult Unavailable() =>
        new(null, "stored_aoi_not_renderable");
}
