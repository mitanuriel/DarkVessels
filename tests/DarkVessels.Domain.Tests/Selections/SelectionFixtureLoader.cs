using DarkVessels.Domain.Selections;
using System.Text.Json;

namespace DarkVessels.Domain.Tests.Selections;

internal static class SelectionFixtureLoader
{
    public static IReadOnlyList<Wgs84Position> LoadExteriorRing(string selectionId)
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

        return rings[0]
            .EnumerateArray()
            .Select(position => new Wgs84Position(
                Longitude: position[0].GetDouble(),
                Latitude: position[1].GetDouble()))
            .ToArray();
    }
}
