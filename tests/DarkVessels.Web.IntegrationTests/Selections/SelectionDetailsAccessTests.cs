using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Selections;

[Collection("WebPostGIS")]
public sealed class SelectionDetailsAccessTests(PostGisSelectionWebFactory factory)
    : IClassFixture<PostGisSelectionWebFactory>
{
    private static readonly Guid UnknownSelectionId = Guid.Parse("d59a3c72-b79d-4e4c-a69a-57a4c25f6852");

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task GetDetails_WhenBuyerRequestsOwnSelection_RendersTheReview()
    {
        await factory.ResetSelectionsAsync();
        using var client = CreateNoRedirectClient();

        var response = await SignInAndGetDetailsAsync(client, "buyer-a", PostGisSelectionWebFactory.BuyerASelectionId);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Selection review", html, StringComparison.Ordinal);
        Assert.Contains("id=\"selection-review-map\"", html, StringComparison.Ordinal);
        Assert.Contains("data-aoi-geojson", html, StringComparison.Ordinal);
        Assert.Contains("selection-review-map.js", html, StringComparison.Ordinal);
        Assert.Contains("sentinel-1, sentinel-2", html, StringComparison.Ordinal);
        Assert.Matches("id=\"selection-source-mode\">\\s*fixture\\s*</dd>", html);
        Assert.Contains("2024-09-09", html, StringComparison.Ordinal);
        Assert.Contains("2024-10-09", html, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", html, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", html, StringComparison.Ordinal);
    }

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task GetDetails_WhenAnalystRequestsSameOrganisationSelection_RendersTheReview()
    {
        await factory.ResetSelectionsAsync();
        using var client = CreateNoRedirectClient();

        var response = await SignInAndGetDetailsAsync(client, "analyst-a", PostGisSelectionWebFactory.BuyerBSelectionId);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Selection review", html, StringComparison.Ordinal);
        Assert.Contains("id=\"selection-review-map\"", html, StringComparison.Ordinal);
        Assert.Contains("data-aoi-geojson", html, StringComparison.Ordinal);
        Assert.Contains("sentinel-1", html, StringComparison.Ordinal);
        Assert.Matches("id=\"selection-source-mode\">\\s*fixture\\s*</dd>", html);
        Assert.DoesNotContain("buyer-b", html, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", html, StringComparison.Ordinal);
    }

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task GetDetails_WhenBuyerRequestsAnotherBuyersSelection_ReturnsTheSameSafeNotFoundAsUnknownId()
    {
        await factory.ResetSelectionsAsync();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", PostGisSelectionWebFactory.BuyerASelectionId);

        var unownedResponse = await client.GetAsync(DetailsPath(PostGisSelectionWebFactory.BuyerBSelectionId));
        var unknownResponse = await client.GetAsync(DetailsPath(UnknownSelectionId));

        var unownedBody = await AssertSafeNotFoundAsync(unownedResponse);
        var unknownBody = await AssertSafeNotFoundAsync(unknownResponse);

        Assert.Equal(unownedBody, unknownBody);
    }

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task GetDetails_WhenBuyerRequestsAnotherOrganisationsSelection_ReturnsSafeNotFound()
    {
        await factory.ResetSelectionsAsync();
        using var client = CreateNoRedirectClient();

        var response = await SignInAndGetDetailsAsync(client, "buyer-c", PostGisSelectionWebFactory.BuyerASelectionId);

        await AssertSafeNotFoundAsync(response);
    }

    private HttpClient CreateNoRedirectClient() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false
    });

    private async Task<HttpResponseMessage> SignInAndGetDetailsAsync(HttpClient client, string userId, Guid selectionId)
    {
        await SignInAsync(client, userId, selectionId);
        return await client.GetAsync(DetailsPath(selectionId));
    }

    private async Task SignInAsync(HttpClient client, string userId, Guid selectionId)
    {
        var returnUrl = DetailsPath(selectionId);
        var loginPage = await client.GetAsync($"/account/login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        var loginPageHtml = await loginPage.Content.ReadAsStringAsync();
        var antiForgeryToken = ExtractAntiForgeryToken(loginPageHtml);

        Assert.Equal(HttpStatusCode.OK, loginPage.StatusCode);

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

    private static async Task<string> AssertSafeNotFoundAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("buyer-a", body, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", body, StringComparison.Ordinal);
        Assert.DoesNotContain("sentinel-1", body, StringComparison.Ordinal);
        Assert.DoesNotContain("2024-09-09", body, StringComparison.Ordinal);
        Assert.DoesNotContain("2024-10-09", body, StringComparison.Ordinal);
        Assert.DoesNotContain("selection-review-map", body, StringComparison.Ordinal);
        Assert.DoesNotContain("data-aoi-geojson", body, StringComparison.Ordinal);
        Assert.DoesNotContain(PostGisSelectionWebFactory.BuyerASelectionId.ToString(), body, StringComparison.Ordinal);
        Assert.DoesNotContain(PostGisSelectionWebFactory.BuyerBSelectionId.ToString(), body, StringComparison.Ordinal);
        return body;
    }

    private static string DetailsPath(Guid selectionId) => $"/selections/{selectionId:D}";

    private static string ExtractAntiForgeryToken(string html)
    {
        var match = Regex.Match(
            html,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"(?<token>[^\"]+)\"",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        Assert.True(match.Success, "Expected the login form to include an anti-forgery token.");
        return WebUtility.HtmlDecode(match.Groups["token"].Value);
    }
}
