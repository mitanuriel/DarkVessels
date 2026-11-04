using System.Text.Json;

namespace DarkVessels.Web.IntegrationTests.Selections;

internal static class WebSelectionFixtureLoader
{
    public static string LoadGeometry(string selectionId)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "selections.geojson");
        using var document = JsonDocument.Parse(File.ReadAllText(path));

        var feature = document.RootElement
            .GetProperty("features")
            .EnumerateArray()
            .Single(candidate => candidate.GetProperty("id").GetString() == selectionId);

        return feature.GetProperty("geometry").GetRawText();
    }
}
