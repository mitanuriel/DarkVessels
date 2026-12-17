using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using DarkVessels.Domain.Access;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using NetTopologySuite.Geometries;

namespace DarkVessels.Web.IntegrationTests.Selections;

public sealed class SelectionReviewMapTests(SelectionReviewWebFactory factory)
    : IClassFixture<SelectionReviewWebFactory>
{
    private static readonly Guid FixtureSelectionId = Guid.Parse("80a5e635-c25c-4ba5-9eb2-6db9f1e0f2a5");

    [Fact]
    public async Task GetDetails_WhenBuyerCanViewSelection_RendersReadOnlyMapWithNarrowGeoJson()
    {
        factory.ResetReviewServices();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", DetailsPath(FixtureSelectionId));

        var pageResponse = await client.GetAsync(DetailsPath(FixtureSelectionId));
        var html = await pageResponse.Content.ReadAsStringAsync();
        var scriptResponse = await client.GetAsync("/js/selection-review-map.js");
        var sharedMapResponse = await client.GetAsync("/js/read-only-leaflet-map.js");
        var script = await scriptResponse.Content.ReadAsStringAsync();
        var sharedMapScript = await sharedMapResponse.Content.ReadAsStringAsync();
        var geoJson = ExtractAoiGeoJson(html);
        using var geometry = JsonDocument.Parse(geoJson);
        var requester = Assert.Single(factory.ReadService.FindRequesters);

        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Contains("<figure id=\"selection-review-map\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-describedby=\"selection-review-map-description selection-review-map-status\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"selection-review-map-description\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"selection-review-map-status\" aria-live=\"polite\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"selection-review-map-status\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"Read-only selected area of interest map\"", html, StringComparison.Ordinal);
        Assert.Contains("JavaScript is required to display the selected area map.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Loading selected area map.", html, StringComparison.Ordinal);
        Assert.Contains("leaflet@1.9.4", html, StringComparison.Ordinal);
        Assert.Contains("read-only-leaflet-map.js", html, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, scriptResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, sharedMapResponse.StatusCode);
        Assert.Contains("fitBounds", script, StringComparison.Ordinal);
        Assert.DoesNotContain(".on(\"click\"", script, StringComparison.Ordinal);
        Assert.Contains("createReadOnlyMap", sharedMapScript, StringComparison.Ordinal);
        Assert.Equal("Polygon", geometry.RootElement.GetProperty("type").GetString());
        Assert.Equal(10d, geometry.RootElement.GetProperty("coordinates")[0][0][0].GetDouble());
        Assert.Equal(56d, geometry.RootElement.GetProperty("coordinates")[0][0][1].GetDouble());
        Assert.Equal(new RequestingUser("buyer-a", "org-alpha", PlatformRole.Buyer), requester);
        Assert.DoesNotContain("buyer-a", html, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetDetails_WhenStoredAoiCannotBeSafelyRendered_ShowsSafeFallbackWithoutGeoJson()
    {
        factory.ResetReviewServices();
        factory.ReadService.UseSelection(CreateSelectionWithUnsupportedSrid());
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", DetailsPath(FixtureSelectionId));

        var response = await client.GetAsync(DetailsPath(FixtureSelectionId));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("id=\"selection-review-map-unavailable\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"selection-review-map\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-aoi-geojson", html, StringComparison.Ordinal);
        Assert.DoesNotContain("10.01", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetReviewMapScript_ContainsClientSideWgs84AndDistinctVertexDefence()
    {
        using var client = CreateNoRedirectClient();

        var response = await client.GetAsync("/js/selection-review-map.js");
        var script = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Matches("coordinate\\[0\\]\\s*>=\\s*-180", script);
        Assert.Matches("coordinate\\[0\\]\\s*<=\\s*180", script);
        Assert.Matches("coordinate\\[1\\]\\s*>=\\s*-90", script);
        Assert.Matches("coordinate\\[1\\]\\s*<=\\s*90", script);
        Assert.Contains("hasThreeDistinctVertices", script, StringComparison.Ordinal);
        Assert.Contains("new Set(", script, StringComparison.Ordinal);
    }

    private HttpClient CreateNoRedirectClient() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false
    });

    private async Task SignInAsync(HttpClient client, string userId, string returnUrl)
    {
        var antiForgeryToken = await GetAntiForgeryTokenAsync(client, $"/account/login?returnUrl={Uri.EscapeDataString(returnUrl)}");

        var response = await client.PostAsync(
            $"/account/login?returnUrl={Uri.EscapeDataString(returnUrl)}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.UserId"] = userId,
                ["Input.Password"] = factory.FixturePassword,
                ["__RequestVerificationToken"] = antiForgeryToken
            }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal(returnUrl, response.Headers.Location.OriginalString);
    }

    private static string ExtractAoiGeoJson(string html)
    {
        var match = Regex.Match(
            html,
            "data-aoi-geojson=\"(?<geometry>[^\"]+)\"",
            RegexOptions.CultureInvariant);

        Assert.True(match.Success, "Expected the read-only map to receive a GeoJSON data attribute.");
        return WebUtility.HtmlDecode(match.Groups["geometry"].Value);
    }

    private static async Task<string> GetAntiForgeryTokenAsync(HttpClient client, string path)
    {
        var page = await client.GetAsync(path);
        var html = await page.Content.ReadAsStringAsync();
        var match = Regex.Match(
            html,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"(?<token>[^\"]+)\"",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.True(match.Success, "Expected the form to include an anti-forgery token.");
        return WebUtility.HtmlDecode(match.Groups["token"].Value);
    }

    private static string DetailsPath(Guid selectionId) => $"/selections/{selectionId:D}";

    private static PersistedDataSelection CreateSelectionWithUnsupportedSrid() => new()
    {
        Id = FixtureSelectionId,
        OwnerUserId = "buyer-a",
        OrganisationId = "org-alpha",
        SourceMode = "fixture",
        StartDate = new DateOnly(2024, 9, 9),
        EndDate = new DateOnly(2024, 10, 9),
        RequestedCollections = ["sentinel-1"],
        AreaOfInterest = new GeometryFactory(new PrecisionModel(), srid: 3857).CreatePolygon(
        [
            new Coordinate(10, 56),
            new Coordinate(10.01, 56),
            new Coordinate(10.01, 56.01),
            new Coordinate(10, 56.01),
            new Coordinate(10, 56)
        ])
    };
}
