using System.Text;
using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Results;

namespace DarkVessels.Infrastructure.IntegrationTests.Results;

public sealed class FixtureResultMarkerCatalogTests
{
    public static IEnumerable<object[]> InvalidFixtureContracts()
    {
        yield return
        [
            CanonicalMarkerJson,
            CanonicalManifestJson.Replace("\"schemaVersion\": 1", "\"schemaVersion\": 2", StringComparison.Ordinal),
            "schema version 1"
        ];
        yield return
        [
            CanonicalMarkerJson,
            CanonicalManifestJson.Replace("\"defaultSourceMode\": \"fixture\"", "\"defaultSourceMode\": \"live\"", StringComparison.Ordinal),
            "default source mode"
        ];
        yield return
        [
            CanonicalMarkerJson,
            CanonicalManifestJson.Replace("\"markers.geojson\"", "\"other.geojson\"", StringComparison.Ordinal),
            "markers.geojson"
        ];
        yield return
        [
            """
            {
              "type": "Feature",
              "features": []
            }
            """,
            CanonicalManifestJson,
            "FeatureCollection"
        ];
        yield return
        [
            """
            {
              "type": "FeatureCollection",
              "features": []
            }
            """,
            CanonicalManifestJson,
            "at least one feature"
        ];
        yield return
        [
            FeatureCollection(CanonicalFeatureJson, CanonicalFeatureJson),
            CanonicalManifestJson,
            "duplicated"
        ];
        yield return
        [
            FeatureCollection(CanonicalFeatureJson.Replace("\"type\": \"Feature\"", "\"type\": \"Point\"", StringComparison.Ordinal)),
            CanonicalManifestJson,
            "GeoJSON Feature"
        ];
        yield return
        [
            FeatureCollection(CanonicalFeatureJson.Replace("Simulated demo marker", "Unlabelled marker", StringComparison.Ordinal)),
            CanonicalManifestJson,
            "simulated demo marker label"
        ];
        yield return
        [
            FeatureCollection(CanonicalFeatureJson.Replace("\"type\": \"Point\"", "\"type\": \"LineString\"", StringComparison.Ordinal)),
            CanonicalManifestJson,
            "GeoJSON Point"
        ];
        yield return
        [
            FeatureCollection(CanonicalFeatureJson.Replace("[10.003, 56.004]", "[10.003]", StringComparison.Ordinal)),
            CanonicalManifestJson,
            "longitude and latitude"
        ];
        yield return
        [
            FeatureCollection(CanonicalFeatureJson.Replace("[10.003, 56.004]", "[\"not-a-number\", 56.004]", StringComparison.Ordinal)),
            CanonicalManifestJson,
            "finite number"
        ];
    }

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
    public void FindFor_WhenLiveResultHasNoFixtureMarkerSet_ReturnsNoMarkers()
    {
        var catalog = FixtureResultMarkerCatalog.LoadEmbedded();

        var markers = catalog.FindFor(InvestigationResult.CreateLive(
            resultId: $"cdse-preview-{new string('a', 64)}",
            sourceIdentifier: "S1A_IW_GRDH_1SDV_20240917T054321",
            acquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
            previewReference: $"preview://v1/{new string('b', 64)}.png"));

        Assert.Empty(markers);
    }

    [Theory]
    [MemberData(nameof(InvalidFixtureContracts))]
    public void Load_WhenFixtureContractViolatesItsNarrowMarkerSchema_RejectsIt(
        string markerJson,
        string manifestJson,
        string expectedMessageFragment)
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Load(markerJson, manifestJson));

        Assert.Contains(expectedMessageFragment, exception.Message, StringComparison.OrdinalIgnoreCase);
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
        string? markerSetId = "markers-fixture-s1-success") => InvestigationResult.Create(
        resultId,
        sourceMode,
        sourceIdentifier: "fixture-s1-dk-001",
        acquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
        previewReference: "fixture://v1/previews/fixture-s1-demo.svg",
        processingSummary: "Simulated fixture processing; no vessel-detection model was run.",
        markerSetId);

    private const string CanonicalManifestJson = """
        {
          "schemaVersion": 1,
          "defaultSourceMode": "fixture",
          "files": {
            "markers": "markers.geojson"
          }
        }
        """;

    private const string CanonicalFeatureJson = """
        {
          "type": "Feature",
          "id": "marker-demo-001",
          "properties": {
            "markerSetId": "markers-fixture-s1-success",
            "resultId": "fixture-result-s1-success",
            "label": "Simulated demo marker",
            "isSimulated": true
          },
          "geometry": {
            "type": "Point",
            "coordinates": [10.003, 56.004]
          }
        }
        """;

    private const string CanonicalMarkerJson = """
        {
          "type": "FeatureCollection",
          "features": [
            {
              "type": "Feature",
              "id": "marker-demo-001",
              "properties": {
                "markerSetId": "markers-fixture-s1-success",
                "resultId": "fixture-result-s1-success",
                "label": "Simulated demo marker",
                "isSimulated": true
              },
              "geometry": {
                "type": "Point",
                "coordinates": [10.003, 56.004]
              }
            }
          ]
        }
        """;

    private static FixtureResultMarkerCatalog Load(string markerJson, string manifestJson = CanonicalManifestJson)
    {
        using var manifestStream = Utf8Stream(manifestJson);
        using var markersStream = Utf8Stream(markerJson);

        return FixtureResultMarkerCatalog.Load(manifestStream, markersStream);
    }

    private static string FeatureCollection(params string[] features) => $$"""
        {
          "type": "FeatureCollection",
          "features": [{{string.Join(',', features)}}]
        }
        """;

    private static MemoryStream Utf8Stream(string value) => new(Encoding.UTF8.GetBytes(value));
}
