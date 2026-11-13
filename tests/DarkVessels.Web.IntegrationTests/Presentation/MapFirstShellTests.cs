using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Presentation;

public sealed class MapFirstShellTests(Authentication.DarkVesselsWebFactory factory)
    : IClassFixture<Authentication.DarkVesselsWebFactory>
{
    [Fact]
    public async Task GetHome_WhenVisitorArrives_RendersThePublicMapFirstShellWithoutProtectedData()
    {
        using var client = CreateNoRedirectClient();

        var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("<!DOCTYPE html>", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/css/site.css", html, StringComparison.Ordinal);
        Assert.Contains("id=\"skip-to-main\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"main-content\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"fixture-mode-badge\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"site-navigation-trigger\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-controls=\"site-navigation\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-expanded=\"false\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"site-navigation\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"site-navigation-no-script\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"site-hierarchy-back\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"home-map\"", html, StringComparison.Ordinal);
        Assert.Contains("role=\"region\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"Read-only illustrative global map\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-describedby=\"home-map-fallback\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"home-map-fallback\"", html, StringComparison.Ordinal);
        Assert.Contains("/js/site-navigation.js", html, StringComparison.Ordinal);
        Assert.Contains("id=\"site-navigation-register\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/account/register\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/account/login\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", html, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", html, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture-s1", html, StringComparison.Ordinal);
        Assert.DoesNotContain("/selections/new", html, StringComparison.Ordinal);
        Assert.DoesNotContain("/orders", html, StringComparison.Ordinal);
        Assert.DoesNotContain("/checkout", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetNewSelection_WhenBuyerIsAuthenticated_RendersOnlyImplementedBuyerNavigation()
    {
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", "/selections/new");

        var response = await client.GetAsync("/selections/new");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("id=\"fixture-mode-badge\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"site-navigation-trigger\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"site-navigation-new-request\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/selections/new\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"site-navigation-my-orders\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/orders\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"site-hierarchy-back\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/\">Back to home</a>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("href=\"/checkout\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"site-navigation-operations\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetNewSelection_WhenMaritimeAnalystIsAuthenticated_RendersOnlyImplementedAnalystNavigation()
    {
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "analyst-a", "/selections/new");

        var response = await client.GetAsync("/selections/new");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("id=\"site-navigation-trigger\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"site-navigation-new-request\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/selections/new\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"site-navigation-organisation-orders\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/orders\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("href=\"/checkout\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"site-navigation-operations\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetHome_WhenPlatformOperatorIsAuthenticated_DoesNotRenderCustomerWorkflowNavigation()
    {
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "operator-a", "/");

        var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("id=\"site-navigation-trigger\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"site-navigation-new-request\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("href=\"/selections/new\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("href=\"/orders\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("href=\"/checkout\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"site-navigation-operations\"", html, StringComparison.Ordinal);
    }

    private HttpClient CreateNoRedirectClient() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false
    });

    private async Task SignInAsync(HttpClient client, string userId, string returnUrl)
    {
        var loginPage = await client.GetAsync($"/account/login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        var antiForgeryToken = ExtractAntiForgeryToken(await loginPage.Content.ReadAsStringAsync());

        var response = await client.PostAsync(
            $"/account/login?returnUrl={Uri.EscapeDataString(returnUrl)}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.UserId"] = userId,
                ["Input.Password"] = factory.FixturePassword,
                ["__RequestVerificationToken"] = antiForgeryToken
            }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(returnUrl, response.Headers.Location?.OriginalString);
    }

    private static string ExtractAntiForgeryToken(string html)
    {
        var match = Regex.Match(
            html,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"(?<token>[^\"]+)\"",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        Assert.True(match.Success, "Expected the sign-in form to include an anti-forgery token.");
        return WebUtility.HtmlDecode(match.Groups["token"].Value);
    }
}
