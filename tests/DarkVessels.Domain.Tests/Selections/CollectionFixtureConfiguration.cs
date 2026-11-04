using DarkVessels.Domain.Selections;
using System.Text.Json;

namespace DarkVessels.Domain.Tests.Selections;

internal static class CollectionFixtureConfiguration
{
    public static AllowedCollections LoadAllowedCollections()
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
}
