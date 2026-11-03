using DarkVessels.Domain.Selections;
using Npgsql;
using NpgsqlTypes;
using System.Globalization;

namespace DarkVessels.Infrastructure.Selections;

/// <summary>
/// Uses PostGIS as the authority for OGC polygon validity and WGS84 geographic area.
/// The supplied typed input is structurally validated before it reaches this boundary.
/// </summary>
public sealed class PostGisAoiValidator
{
    private const double SquareMetresPerSquareKilometre = 1_000_000d;
    private const string AoiField = "aoi";

    private readonly string _connectionString;

    public PostGisAoiValidator(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    public async Task<SpatialPolygonValidationResult> ValidateAsync(
        Wgs84PolygonInput polygon,
        AoiAreaLimit areaLimit,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        ArgumentNullException.ThrowIfNull(areaLimit);

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            WITH supplied AS (
                SELECT ST_GeomFromText(@polygon_wkt, 4326) AS geometry
            ),
            checked AS (
                SELECT geometry, ST_IsValid(geometry, 0) AS is_valid
                FROM supplied
            )
            SELECT
                is_valid,
                CASE WHEN is_valid THEN ST_Area(geometry::geography) END AS area_square_metres
            FROM checked;
            """;
        command.Parameters.AddWithValue(
            "polygon_wkt",
            NpgsqlDbType.Text,
            CreatePolygonWkt(polygon));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException("PostGIS AOI validation did not return a result.");
        }

        if (!reader.GetBoolean(0))
        {
            return Invalid("invalid_geometry");
        }

        var areaSquareMetres = reader.GetDouble(1);
        if (areaSquareMetres / SquareMetresPerSquareKilometre > areaLimit.MaximumSquareKilometres)
        {
            return Invalid("area_exceeds_limit");
        }

        return new SpatialPolygonValidationResult(Error: null);
    }

    private static SpatialPolygonValidationResult Invalid(string code) =>
        new(new SpatialPolygonValidationError(AoiField, code));

    private static string CreatePolygonWkt(Wgs84PolygonInput polygon)
    {
        var coordinates = string.Join(
            ", ",
            polygon.Positions.Select(position => string.Format(
                CultureInfo.InvariantCulture,
                "{0:R} {1:R}",
                position.Longitude,
                position.Latitude)));

        return $"POLYGON(({coordinates}))";
    }
}
