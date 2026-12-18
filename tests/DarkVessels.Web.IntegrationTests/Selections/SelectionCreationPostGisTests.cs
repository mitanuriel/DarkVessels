using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Selections;

[Collection("WebPostGIS")]
public sealed class SelectionCreationPostGisTests(PostGisSelectionWebFactory factory)
    : IClassFixture<PostGisSelectionWebFactory>
{
    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task PostCreate_WhenBuyerSubmitsValidDraft_PersistsTrustedOwnershipAndRedirectsToReview()
    {
        await factory.ResetSelectionsAsync();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a");
        var antiForgeryToken = await GetAntiForgeryTokenAsync(client);

        var response = await client.PostAsync(
            "/selections/new?handler=create",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>(
                    "Input.AoiGeoJson",
                    WebSelectionFixtureLoader.LoadGeometry("selection-valid-both")),
                new KeyValuePair<string, string>("Input.StartDate", "2024-09-09"),
                new KeyValuePair<string, string>("Input.EndDate", "2024-10-09"),
                new KeyValuePair<string, string>("Input.Collections", "sentinel-2"),
                new KeyValuePair<string, string>("Input.Collections", "sentinel-1"),
                new KeyValuePair<string, string>("__RequestVerificationToken", antiForgeryToken)
            ]));

        var selections = await factory.GetSelectionsAsync();
        var created = Assert.Single(selections, selection => selection.OwnerUserId == "buyer-a" &&
            selection.AreaOfInterest.Coordinate.X == 10.02d);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal($"/selections/{created.Id}", response.Headers.Location.OriginalString);
        Assert.Equal("org-alpha", created.OrganisationId);
        Assert.Equal("fixture", created.SourceMode);
        Assert.Equal(new DateOnly(2024, 9, 9), created.StartDate);
        Assert.Equal(new DateOnly(2024, 10, 9), created.EndDate);
        Assert.Equal(["sentinel-1", "sentinel-2"], created.RequestedCollections);
        Assert.Equal(4326, created.AreaOfInterest.SRID);
        Assert.Equal(10.02d, created.AreaOfInterest.Coordinate.X);
        Assert.Equal(56d, created.AreaOfInterest.Coordinate.Y);
    }

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task PostCreate_WhenSpatialValidationRejectsTheDraft_RendersSafeErrorAndDoesNotPersist()
    {
        await factory.ResetSelectionsAsync();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a");
        var antiForgeryToken = await GetAntiForgeryTokenAsync(client);

        var response = await client.PostAsync(
            "/selections/new?handler=create",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>(
                    "Input.AoiGeoJson",
                    WebSelectionFixtureLoader.LoadGeometry("selection-invalid-bowtie")),
                new KeyValuePair<string, string>("Input.StartDate", "2024-09-09"),
                new KeyValuePair<string, string>("Input.EndDate", "2024-10-09"),
                new KeyValuePair<string, string>("Input.Collections", "sentinel-1"),
                new KeyValuePair<string, string>("__RequestVerificationToken", antiForgeryToken)
            ]));
        var html = await response.Content.ReadAsStringAsync();
        var selections = await factory.GetSelectionsAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("The AOI polygon is not valid.", html, StringComparison.Ordinal);
        Assert.Equal(3, selections.Count);
    }

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task PostCreate_WhenAoiExceedsConfiguredArea_RendersSafeErrorAndDoesNotPersist()
    {
        await factory.ResetSelectionsAsync();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a");
        var antiForgeryToken = await GetAntiForgeryTokenAsync(client);

        var response = await client.PostAsync(
            "/selections/new?handler=create",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>(
                    "Input.AoiGeoJson",
                    WebSelectionFixtureLoader.LoadGeometry("selection-over-area")),
                new KeyValuePair<string, string>("Input.StartDate", "2024-09-09"),
                new KeyValuePair<string, string>("Input.EndDate", "2024-10-09"),
                new KeyValuePair<string, string>("Input.Collections", "sentinel-1"),
                new KeyValuePair<string, string>("__RequestVerificationToken", antiForgeryToken)
            ]));
        var html = await response.Content.ReadAsStringAsync();
        var selections = await factory.GetSelectionsAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Your selected area exceeds 25 km². Zoom in and draw a smaller area.", WebUtility.HtmlDecode(html), StringComparison.Ordinal);
        Assert.Equal(3, selections.Count);
    }

    private HttpClient CreateNoRedirectClient() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false
    });

    private async Task SignInAsync(HttpClient client, string userId)
    {
        var antiForgeryToken = await GetAntiForgeryTokenAsync(client, "/account/login?returnUrl=%2Fselections%2Fnew");

        var response = await client.PostAsync(
            "/account/login?returnUrl=%2Fselections%2Fnew",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.UserId"] = userId,
                ["Input.Password"] = factory.FixturePassword,
                ["__RequestVerificationToken"] = antiForgeryToken
            }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static async Task<string> GetAntiForgeryTokenAsync(HttpClient client, string path = "/selections/new")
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
}
