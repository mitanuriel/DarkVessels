using DarkVessels.Domain.Selections;
using System.Globalization;
using System.Text.Json;

namespace DarkVessels.Infrastructure.IntegrationTests.Selections;

internal static class SpatialFixtureLoader
{
    public static AoiAreaLimit LoadApprovedAoiAreaLimit()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "manifest.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));

        var maximumSquareKilometres = document.RootElement
            .GetProperty("configuration")
            .GetProperty("maxAoiAreaKm2")
            .GetDouble();

        return new AoiAreaLimit(maximumSquareKilometres);
    }

    public static Wgs84PolygonInput LoadStructuralPolygon(string selectionId)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "selections.geojson");
        using var document = JsonDocument.Parse(File.ReadAllText(path));

        var feature = document.RootElement
            .GetProperty("features")
            .EnumerateArray()
            .Single(candidate => candidate.GetProperty("id").GetString() == selectionId);

        var geometry = feature.GetProperty("geometry");
        if (geometry.GetProperty("type").GetString() != "Polygon")
        {
            throw new InvalidOperationException($"Fixture selection '{selectionId}' must be a Polygon.");
        }

        var rings = geometry.GetProperty("coordinates");
        if (rings.GetArrayLength() != 1)
        {
            throw new InvalidOperationException(
                $"Fixture selection '{selectionId}' must contain exactly one exterior ring.");
        }

        var positions = rings[0]
            .EnumerateArray()
            .Select(position => new Wgs84Position(
                Longitude: position[0].GetDouble(),
                Latitude: position[1].GetDouble()))
            .ToArray();

        var result = Wgs84PolygonInput.TryCreate(positions);
        if (!result.IsValid)
        {
            throw new InvalidOperationException(
                $"Fixture selection '{selectionId}' is not a structurally valid WGS84 exterior ring.");
        }

        return result.Value!;
    }

    public static RequestedCollections LoadRequestedCollections(string selectionId)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "selections.geojson");
        using var document = JsonDocument.Parse(File.ReadAllText(path));

        var feature = document.RootElement
            .GetProperty("features")
            .EnumerateArray()
            .Single(candidate => candidate.GetProperty("id").GetString() == selectionId);

        var collectionIds = feature
            .GetProperty("properties")
            .GetProperty("collections")
            .EnumerateArray()
            .Select(item => item.GetString() ?? throw new InvalidOperationException(
                $"Fixture selection '{selectionId}' must contain string collection IDs."))
            .ToArray();

        var result = RequestedCollections.TryCreate(collectionIds, LoadAllowedCollections());
        if (!result.IsValid)
        {
            throw new InvalidOperationException(
                $"Fixture selection '{selectionId}' must contain valid requested collections.");
        }

        return result.Value!;
    }

    public static (DateOnly StartDate, DateOnly EndDate) LoadDates(string selectionId)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "selections.geojson");
        using var document = JsonDocument.Parse(File.ReadAllText(path));

        var properties = document.RootElement
            .GetProperty("features")
            .EnumerateArray()
            .Single(candidate => candidate.GetProperty("id").GetString() == selectionId)
            .GetProperty("properties");

        return (
            ParseFixtureDate(properties.GetProperty("startDate"), selectionId, "startDate"),
            ParseFixtureDate(properties.GetProperty("endDate"), selectionId, "endDate"));
    }

    private static AllowedCollections LoadAllowedCollections()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "manifest.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));

        var collectionIds = document.RootElement
            .GetProperty("configuration")
            .GetProperty("allowedCollections")
            .EnumerateArray()
            .Select(item => item.GetString() ?? throw new InvalidOperationException(
                "Fixture allowed collection IDs must be strings."))
            .ToArray();

        return new AllowedCollections(collectionIds);
    }

    private static DateOnly ParseFixtureDate(JsonElement value, string selectionId, string propertyName)
    {
        var rawValue = value.GetString();
        if (!DateOnly.TryParseExact(
                rawValue,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed))
        {
            throw new InvalidOperationException(
                $"Fixture selection '{selectionId}' must contain a {propertyName} in yyyy-MM-dd format.");
        }

        return parsed;
    }
}
