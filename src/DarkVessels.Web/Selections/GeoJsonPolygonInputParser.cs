using System.Text.Json;
using DarkVessels.Domain.Selections;

namespace DarkVessels.Web.Selections;

/// <summary>
/// Translates the deliberately narrow browser boundary of one bare GeoJSON Polygon
/// geometry into the domain's structurally validated WGS84 exterior-ring input.
/// </summary>
public sealed class GeoJsonPolygonInputParser
{
    private const string InvalidGeoJsonCode = "aoi_invalid_geojson";

    public GeoJsonPolygonParseResult TryParse(string? geoJson)
    {
        if (string.IsNullOrWhiteSpace(geoJson))
        {
            return Invalid("aoi_required");
        }

        try
        {
            using var document = JsonDocument.Parse(geoJson);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("type", out var type) ||
                type.ValueKind != JsonValueKind.String)
            {
                return Invalid(InvalidGeoJsonCode);
            }

            if (!string.Equals(type.GetString(), "Polygon", StringComparison.Ordinal))
            {
                return Invalid("aoi_unsupported_shape");
            }

            if (!root.TryGetProperty("coordinates", out var rings) ||
                rings.ValueKind != JsonValueKind.Array)
            {
                return Invalid(InvalidGeoJsonCode);
            }

            if (rings.GetArrayLength() != 1)
            {
                return Invalid("aoi_unsupported_shape");
            }

            var exteriorRing = rings[0];
            if (exteriorRing.ValueKind != JsonValueKind.Array)
            {
                return Invalid(InvalidGeoJsonCode);
            }

            var positions = new List<Wgs84Position>();
            foreach (var position in exteriorRing.EnumerateArray())
            {
                if (position.ValueKind != JsonValueKind.Array || position.GetArrayLength() != 2 ||
                    position[0].ValueKind != JsonValueKind.Number ||
                    position[1].ValueKind != JsonValueKind.Number ||
                    !position[0].TryGetDouble(out var longitude) ||
                    !position[1].TryGetDouble(out var latitude))
                {
                    return Invalid(InvalidGeoJsonCode);
                }

                positions.Add(new Wgs84Position(longitude, latitude));
            }

            var structuralResult = Wgs84PolygonInput.TryCreate(positions);
            return new(structuralResult.Value, structuralResult.Error);
        }
        catch (JsonException)
        {
            return Invalid(InvalidGeoJsonCode);
        }
    }

    private static GeoJsonPolygonParseResult Invalid(string code) =>
        new(
            Value: null,
            Error: new PolygonInputValidationError(
                Field: "aoi",
                Code: code));
}

public sealed record GeoJsonPolygonParseResult(
    Wgs84PolygonInput? Value,
    PolygonInputValidationError? Error)
{
    public bool IsValid => Value is not null;
}
