using System.Text.Json;
using DarkVessels.Domain.Selections;

namespace DarkVessels.Infrastructure.IntegrationTests.Providers;

internal static class CopernicusAoiFixture
{
    // Keep both rings inside the synthetic Process offer's footprint.
    internal static Wgs84PolygonInput CreateRing(int distinctPositions)
    {
        var positions = Enumerable.Range(0, distinctPositions)
            .Select(index =>
            {
                var angle = index * Math.Tau / distinctPositions;
                return new Wgs84Position(
                    10.005 + (0.001 * Math.Cos(angle)),
                    56.005 + (0.001 * Math.Sin(angle)));
            })
            .ToList();
        positions.Add(positions[0]);
        return Wgs84PolygonInput.TryCreate(positions).Value ??
            throw new InvalidOperationException("The boundary fixture must be a valid closed ring.");
    }

    internal static void AssertAtLimit(Wgs84PolygonInput area, JsonElement geometry)
    {
        var ring = Assert.Single(geometry.GetProperty("coordinates").EnumerateArray());
        Assert.Equal(512, ring.GetArrayLength());
        var index = 0;
        foreach (var point in ring.EnumerateArray())
        {
            var expected = area.Positions[index++];
            Assert.Equal(2, point.GetArrayLength());
            Assert.Equal(expected.Longitude, point[0].GetDouble());
            Assert.Equal(expected.Latitude, point[1].GetDouble());
        }
    }
}
