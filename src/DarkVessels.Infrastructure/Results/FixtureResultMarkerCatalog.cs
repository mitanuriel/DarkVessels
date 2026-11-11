using System.Text.Json;
using DarkVessels.Domain.Investigations;

namespace DarkVessels.Infrastructure.Results;

/// <summary>
/// Resolves the versioned, embedded fixture markers that are eligible for a
/// persisted fixture result. It never creates a marker from live or partial
/// result metadata.
/// </summary>
public interface IFixtureResultMarkerCatalog
{
    IReadOnlyList<FixtureResultMarker> FindFor(InvestigationResult result);
}

/// <summary>
/// The only marker fields permitted to cross from the trusted fixture contract
/// into the result-map presentation.
/// </summary>
public sealed record FixtureResultMarker(
    string Id,
    double Latitude,
    double Longitude,
    string Label);

public sealed class FixtureResultMarkerCatalog : IFixtureResultMarkerCatalog
{
    private const string FixtureSourceMode = "fixture";
    private const string SimulatedDemoLabel = "Simulated demo marker";
    private const string ManifestResourceName = "DarkVessels.Infrastructure.Fixtures.v1.manifest.json";
    private const string MarkersResourceName = "DarkVessels.Infrastructure.Fixtures.v1.markers.geojson";
    private static readonly IReadOnlyList<FixtureResultMarker> NoMarkers = Array.Empty<FixtureResultMarker>();
    private readonly IReadOnlyDictionary<MarkerLookupKey, IReadOnlyList<FixtureResultMarker>> _markers;

    private FixtureResultMarkerCatalog(
        IReadOnlyDictionary<MarkerLookupKey, IReadOnlyList<FixtureResultMarker>> markers)
    {
        _markers = markers;
    }

    public static FixtureResultMarkerCatalog LoadEmbedded()
    {
        using var manifestStream = OpenEmbeddedFixture(ManifestResourceName);
        using var markersStream = OpenEmbeddedFixture(MarkersResourceName);

        return Load(manifestStream, markersStream);
    }

    /// <summary>
    /// Loads and validates a fixture marker contract. This overload keeps the
    /// contract parser independently testable without exposing fixture files
    /// through an HTTP endpoint.
    /// </summary>
    public static FixtureResultMarkerCatalog Load(Stream manifestStream, Stream markersStream)
    {
        ArgumentNullException.ThrowIfNull(manifestStream);
        ArgumentNullException.ThrowIfNull(markersStream);

        using var manifest = JsonDocument.Parse(manifestStream);
        using var markers = JsonDocument.Parse(markersStream);

        EnsureManifestIsFixtureContractV1(manifest.RootElement);
        return new FixtureResultMarkerCatalog(ReadMarkers(markers.RootElement));
    }

    public IReadOnlyList<FixtureResultMarker> FindFor(InvestigationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (!string.Equals(result.SourceMode, FixtureSourceMode, StringComparison.Ordinal))
        {
            return NoMarkers;
        }

        var key = new MarkerLookupKey(result.ResultId, result.MarkerSetId);
        return _markers.GetValueOrDefault(key, NoMarkers);
    }

    private static Stream OpenEmbeddedFixture(string resourceName) =>
        typeof(FixtureResultMarkerCatalog).Assembly.GetManifestResourceStream(resourceName)
        ?? throw new InvalidOperationException($"Embedded fixture resource '{resourceName}' was not found.");

    private static void EnsureManifestIsFixtureContractV1(JsonElement manifest)
    {
        if (RequiredPositiveInt(manifest, "schemaVersion", "fixture manifest") != 1)
        {
            throw new InvalidOperationException("Only fixture manifest schema version 1 is supported.");
        }

        if (!string.Equals(
                RequiredString(manifest, "defaultSourceMode", "fixture manifest"),
                FixtureSourceMode,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Fixture manifest must use default source mode '{FixtureSourceMode}'.");
        }

        var files = RequiredObject(manifest, "files", "fixture manifest");
        if (!string.Equals(
                RequiredString(files, "markers", "fixture manifest files"),
                "markers.geojson",
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Fixture manifest must identify markers.geojson as its marker contract.");
        }
    }

    private static IReadOnlyDictionary<MarkerLookupKey, IReadOnlyList<FixtureResultMarker>> ReadMarkers(
        JsonElement root)
    {
        if (!string.Equals(
                RequiredString(root, "type", "fixture markers"),
                "FeatureCollection",
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Fixture markers must be a GeoJSON FeatureCollection.");
        }

        var features = RequiredArray(root, "features", "fixture markers");
        if (features.GetArrayLength() == 0)
        {
            throw new InvalidOperationException("Fixture markers must contain at least one feature.");
        }

        var markerIds = new HashSet<string>(StringComparer.Ordinal);
        var markersByResult = new Dictionary<MarkerLookupKey, List<FixtureResultMarker>>();

        foreach (var feature in features.EnumerateArray())
        {
            var id = RequiredString(feature, "id", "fixture marker feature");
            if (!markerIds.Add(id))
            {
                throw new InvalidOperationException($"Fixture marker '{id}' is duplicated.");
            }

            var marker = ReadMarker(feature, id);
            var properties = RequiredObject(feature, "properties", $"fixture marker '{id}'");
            var key = new MarkerLookupKey(
                RequiredString(properties, "resultId", $"fixture marker '{id}' properties"),
                RequiredString(properties, "markerSetId", $"fixture marker '{id}' properties"));

            if (!markersByResult.TryGetValue(key, out var markers))
            {
                markers = [];
                markersByResult.Add(key, markers);
            }

            markers.Add(marker);
        }

        return markersByResult.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<FixtureResultMarker>)pair.Value.ToArray());
    }

    private static FixtureResultMarker ReadMarker(JsonElement feature, string id)
    {
        var context = $"fixture marker '{id}'";
        if (!string.Equals(RequiredString(feature, "type", context), "Feature", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"{context} must be a GeoJSON Feature.");
        }

        var properties = RequiredObject(feature, "properties", context);
        var label = RequiredString(properties, "label", $"{context} properties");
        if (!string.Equals(label, SimulatedDemoLabel, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"{context} must use the simulated demo marker label.");
        }

        if (!properties.TryGetProperty("isSimulated", out var isSimulated) ||
            isSimulated.ValueKind != JsonValueKind.True)
        {
            throw new InvalidOperationException($"{context} requires isSimulated to be true.");
        }

        _ = RequiredString(properties, "resultId", $"{context} properties");
        _ = RequiredString(properties, "markerSetId", $"{context} properties");

        var geometry = RequiredObject(feature, "geometry", context);
        if (!string.Equals(RequiredString(geometry, "type", $"{context} geometry"), "Point", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"{context} must use a GeoJSON Point geometry.");
        }

        var coordinates = RequiredArray(geometry, "coordinates", $"{context} geometry");
        if (coordinates.GetArrayLength() != 2)
        {
            throw new InvalidOperationException($"{context} coordinates must contain longitude and latitude.");
        }

        var longitude = RequiredFiniteDouble(coordinates[0], $"{context} longitude");
        var latitude = RequiredFiniteDouble(coordinates[1], $"{context} latitude");
        if (longitude is < -180d or > 180d || latitude is < -90d or > 90d)
        {
            throw new InvalidOperationException($"{context} coordinates must be valid WGS84 longitude and latitude.");
        }

        return new FixtureResultMarker(id, latitude, longitude, label);
    }

    private static JsonElement RequiredObject(JsonElement parent, string propertyName, string context)
    {
        if (!parent.TryGetProperty(propertyName, out var value) || value.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException($"{context} requires object property '{propertyName}'.");
        }

        return value;
    }

    private static JsonElement RequiredArray(JsonElement parent, string propertyName, string context)
    {
        if (!parent.TryGetProperty(propertyName, out var value) || value.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException($"{context} requires array property '{propertyName}'.");
        }

        return value;
    }

    private static string RequiredString(JsonElement parent, string propertyName, string context)
    {
        if (!parent.TryGetProperty(propertyName, out var value) ||
            value.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(value.GetString()))
        {
            throw new InvalidOperationException($"{context} requires nonblank string property '{propertyName}'.");
        }

        return value.GetString()!;
    }

    private static int RequiredPositiveInt(JsonElement parent, string propertyName, string context)
    {
        if (!parent.TryGetProperty(propertyName, out var value) ||
            value.ValueKind != JsonValueKind.Number ||
            !value.TryGetInt32(out var parsed) ||
            parsed <= 0)
        {
            throw new InvalidOperationException($"{context} requires positive integer property '{propertyName}'.");
        }

        return parsed;
    }

    private static double RequiredFiniteDouble(JsonElement value, string context)
    {
        if (value.ValueKind != JsonValueKind.Number ||
            !value.TryGetDouble(out var parsed) ||
            !double.IsFinite(parsed))
        {
            throw new InvalidOperationException($"{context} must be a finite number.");
        }

        return parsed;
    }

    private sealed record MarkerLookupKey(string ResultId, string MarkerSetId);
}
