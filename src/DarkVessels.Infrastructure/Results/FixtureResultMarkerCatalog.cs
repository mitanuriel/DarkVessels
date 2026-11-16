using System.Text.Json;
using DarkVessels.Domain.Investigations;
using static DarkVessels.Infrastructure.Fixtures.FixtureContractJson;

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
        using var manifestStream = OpenEmbeddedResource(ManifestResourceName);
        using var markersStream = OpenEmbeddedResource(MarkersResourceName);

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

        EnsureV1FixtureManifest(manifest.RootElement, "markers", "markers.geojson", "marker");
        return new FixtureResultMarkerCatalog(ReadMarkers(markers.RootElement));
    }

    public IReadOnlyList<FixtureResultMarker> FindFor(InvestigationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (!string.Equals(result.SourceMode, FixtureSourceMode, StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(result.MarkerSetId))
        {
            return NoMarkers;
        }

        var key = new MarkerLookupKey(result.ResultId, result.MarkerSetId);
        return _markers.GetValueOrDefault(key, NoMarkers);
    }

    private static Dictionary<MarkerLookupKey, IReadOnlyList<FixtureResultMarker>> ReadMarkers(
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

    private sealed record MarkerLookupKey(string ResultId, string MarkerSetId);
}
