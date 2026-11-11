using System.Text;
using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Results;

namespace DarkVessels.Infrastructure.IntegrationTests.Results;

public sealed class FixtureResultMarkerCatalogTests
{
    [Fact]
    public void FindFor_WhenCanonicalFixtureResultIsRequested_ReturnsOnlyTheKnownSafeDemoMarkers()
    {
        var catalog = FixtureResultMarkerCatalog.LoadEmbedded();

        var markers = catalog.FindFor(CreateResult());

        Assert.Collection(
            markers,
            marker =>
            {
                Assert.Equal("marker-demo-001", marker.Id);
                Assert.Equal(56.004d, marker.Latitude);
                Assert.Equal(10.003d, marker.Longitude);
                Assert.Equal("Simulated demo marker", marker.Label);
            },
            marker =>
            {
                Assert.Equal("marker-demo-002", marker.Id);
                Assert.Equal(56.006d, marker.Latitude);
                Assert.Equal(10.007d, marker.Longitude);
                Assert.Equal("Simulated demo marker", marker.Label);
            });
    }

    [Theory]
    [InlineData("live", "fixture-result-s1-success", "markers-fixture-s1-success")]
    [InlineData("fixture", "fixture-result-not-known", "markers-fixture-s1-success")]
    [InlineData("fixture", "fixture-result-s1-success", "markers-not-known")]
    public void FindFor_WhenResultIsNotTheEligibleTrustedFixture_ReturnsNoMarkers(
        string sourceMode,
        string resultId,
        string markerSetId)
    {
        var catalog = FixtureResultMarkerCatalog.LoadEmbedded();

        var markers = catalog.FindFor(CreateResult(sourceMode, resultId, markerSetId));

        Assert.Empty(markers);
    }

    [Fact]
    public void Load_WhenMarkerIsNotExplicitlySimulated_RejectsTheFixtureContract()
    {
        var markerJson = """
            {
              "type": "FeatureCollection",
              "features": [
                {
                  "type": "Feature",
                  "id": "marker-not-simulated",
                  "properties": {
                    "markerSetId": "markers-fixture-s1-success",
                    "resultId": "fixture-result-s1-success",
                    "label": "Simulated demo marker",
                    "isSimulated": false
                  },
                  "geometry": {
                    "type": "Point",
                    "coordinates": [10.003, 56.004]
                  }
                }
              ]
            }
            """;

        var exception = Assert.Throws<InvalidOperationException>(() => Load(markerJson));

        Assert.Contains("isSimulated", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_WhenMarkerCoordinatesAreOutsideWgs84_RejectsTheFixtureContract()
    {
        var markerJson = """
            {
              "type": "FeatureCollection",
              "features": [
                {
                  "type": "Feature",
                  "id": "marker-invalid-coordinate",
                  "properties": {
                    "markerSetId": "markers-fixture-s1-success",
                    "resultId": "fixture-result-s1-success",
                    "label": "Simulated demo marker",
                    "isSimulated": true
                  },
                  "geometry": {
                    "type": "Point",
                    "coordinates": [181, 56.004]
                  }
                }
              ]
            }
            """;

        var exception = Assert.Throws<InvalidOperationException>(() => Load(markerJson));

        Assert.Contains("WGS84", exception.Message, StringComparison.Ordinal);
    }

    private static InvestigationResult CreateResult(
        string sourceMode = "fixture",
        string resultId = "fixture-result-s1-success",
        string markerSetId = "markers-fixture-s1-success") => InvestigationResult.Create(
        resultId,
        sourceMode,
        sourceIdentifier: "fixture-s1-dk-001",
        acquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
        previewReference: "fixture://v1/previews/fixture-s1-demo.svg",
        processingSummary: "Simulated fixture processing; no vessel-detection model was run.",
        markerSetId);

    private static FixtureResultMarkerCatalog Load(string markerJson)
    {
        using var manifestStream = Utf8Stream(
            """
            {
              "schemaVersion": 1,
              "defaultSourceMode": "fixture",
              "files": {
                "markers": "markers.geojson"
              }
            }
            """);
        using var markersStream = Utf8Stream(markerJson);

        return FixtureResultMarkerCatalog.Load(manifestStream, markersStream);
    }

    private static MemoryStream Utf8Stream(string value) => new(Encoding.UTF8.GetBytes(value));
}
