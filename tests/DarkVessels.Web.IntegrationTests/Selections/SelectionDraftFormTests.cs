using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Selections;

public sealed class SelectionDraftFormTests(Authentication.DarkVesselsWebFactory factory)
    : IClassFixture<Authentication.DarkVesselsWebFactory>
{
    [Fact]
    public async Task PostValidate_WhenBuyerDraftIsInvalid_RendersSafeFieldErrorsWithoutRedirecting()
    {
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a");
        var antiForgeryToken = await GetAntiForgeryTokenAsync(client);

        var response = await client.PostAsync(
            "/selections/new?handler=validate",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.AoiGeoJson"] = "not-json",
                ["Input.StartDate"] = "2024-10-10",
                ["Input.EndDate"] = "2024-09-09",
                ["Input.Collections"] = "sentinel-3",
                ["__RequestVerificationToken"] = antiForgeryToken
            }));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("The AOI must be valid GeoJSON.", html, StringComparison.Ordinal);
        Assert.Contains("The end date must not precede the start date.", html, StringComparison.Ordinal);
        Assert.Contains("Select a supported collection.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"draft-validation-success\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("/selections/", response.Headers.Location?.OriginalString ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostValidate_WhenBuyerDraftIsValid_ConfirmsValidationWithoutCreatingASelection()
    {
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a");
        var antiForgeryToken = await GetAntiForgeryTokenAsync(client);

        var response = await client.PostAsync(
            "/selections/new?handler=validate",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>(
                    "Input.AoiGeoJson",
                    WebSelectionFixtureLoader.LoadGeometry("selection-valid-s1")),
                new KeyValuePair<string, string>("Input.StartDate", "2024-09-09"),
                new KeyValuePair<string, string>("Input.EndDate", "2024-10-09"),
                new KeyValuePair<string, string>("Input.Collections", "sentinel-1"),
                new KeyValuePair<string, string>("Input.Collections", "sentinel-2"),
                new KeyValuePair<string, string>("__RequestVerificationToken", antiForgeryToken)
            ]));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("id=\"draft-validation-success\"", html, StringComparison.Ordinal);
        Assert.Contains("The draft is valid and has not been saved yet.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("/selections/", response.Headers.Location?.OriginalString ?? string.Empty, StringComparison.Ordinal);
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
