namespace DarkVessels.Domain.Selections;

/// <summary>
/// A typed WGS84 exterior-ring input with structural validation only.
/// This is not yet a fully validated area of interest: topology and geographic-area
/// validation are applied by a later spatial-validation boundary.
/// </summary>
public sealed class Wgs84PolygonInput
{
    private Wgs84PolygonInput(IReadOnlyList<Wgs84Position> positions)
    {
        Positions = positions;
    }

    public IReadOnlyList<Wgs84Position> Positions { get; }

    public static PolygonInputCreationResult TryCreate(IReadOnlyList<Wgs84Position>? positions)
    {
        if (positions is null)
        {
            return Invalid("aoi_required");
        }

        var copiedPositions = positions.ToArray();

        if (copiedPositions.Length < 4)
        {
            return Invalid("polygon_too_few_positions");
        }

        if (copiedPositions.Any(position =>
                !double.IsFinite(position.Longitude) ||
                !double.IsFinite(position.Latitude)))
        {
            return Invalid("coordinate_not_finite");
        }

        if (copiedPositions.Any(position =>
                position.Longitude is < -180 or > 180 ||
                position.Latitude is < -90 or > 90))
        {
            return Invalid("coordinate_out_of_bounds");
        }

        if (copiedPositions[0] != copiedPositions[^1])
        {
            return Invalid("polygon_not_closed");
        }

        if (copiedPositions.Take(copiedPositions.Length - 1).Distinct().Count() < 3)
        {
            return Invalid("polygon_insufficient_distinct_vertices");
        }

        return new(new Wgs84PolygonInput(Array.AsReadOnly(copiedPositions)), null);
    }

    private static PolygonInputCreationResult Invalid(string code) =>
        new(
            Value: null,
            Error: new PolygonInputValidationError(
                Field: "aoi",
                Code: code));
}

/// <summary>
/// A two-dimensional WGS84 coordinate in GeoJSON order: longitude, then latitude.
/// </summary>
public sealed record Wgs84Position(double Longitude, double Latitude);

public sealed record PolygonInputCreationResult(
    Wgs84PolygonInput? Value,
    PolygonInputValidationError? Error)
{
    public bool IsValid => Value is not null;
}

public sealed record PolygonInputValidationError(string Field, string Code);
