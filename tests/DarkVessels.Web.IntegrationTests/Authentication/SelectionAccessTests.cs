using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Authentication;

public sealed class SelectionAccessTests(DarkVesselsWebFactory factory) : IClassFixture<DarkVesselsWebFactory>
{
    [Fact]
    public async Task GetNewSelection_WhenAnonymous_RedirectsToTheSignInPage()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/selections/new");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("/account/login", response.Headers.Location.AbsolutePath, ignoreCase: true);
    }

    [Fact]
    public async Task PostLogin_WhenBuyerAFixtureCredentialsAreValid_EstablishesASelectionSession()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await SignInAsync(client, "buyer-a");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("/selections/new", response.Headers.Location.OriginalString);

        var selectionPage = await client.GetAsync("/selections/new");
        var selectionPageHtml = await selectionPage.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, selectionPage.StatusCode);
        Assert.Contains("id=\"selection-map\"", selectionPageHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"site-navigation-my-orders\"", selectionPageHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("Buyer A", selectionPageHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", selectionPageHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetNewSelection_WhenAnalystAFixtureCredentialsAreValid_AllowsTheSameOrganisationRole()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var signInResponse = await SignInAsync(client, "analyst-a");
        var selectionPage = await client.GetAsync("/selections/new");
        var selectionPageHtml = await selectionPage.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Redirect, signInResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, selectionPage.StatusCode);
        Assert.Contains("id=\"selection-map\"", selectionPageHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"site-navigation-organisation-orders\"", selectionPageHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("Analyst A", selectionPageHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", selectionPageHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetNewSelection_WhenPlatformOperatorSignsIn_RedirectsToSafeAccessDeniedPage()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var signInResponse = await SignInAsync(client, "operator-a");
        var selectionPage = await client.GetAsync("/selections/new");
        Assert.NotNull(selectionPage.Headers.Location);
        var accessDeniedPage = await client.GetAsync(selectionPage.Headers.Location);
        var accessDeniedPageHtml = await accessDeniedPage.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Redirect, signInResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, selectionPage.StatusCode);
        Assert.Equal("/account/access-denied", selectionPage.Headers.Location.AbsolutePath, ignoreCase: true);
        Assert.Equal(HttpStatusCode.OK, accessDeniedPage.StatusCode);
        Assert.Contains("Access denied", accessDeniedPageHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", accessDeniedPageHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetSelectionDetails_WhenPlatformOperatorSignsIn_RedirectsToSafeAccessDeniedPage()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var signInResponse = await SignInAsync(client, "operator-a");
        var selectionPage = await client.GetAsync("/selections/a3770d98-0a2b-41aa-a79d-03c4e1ef571f");

        Assert.Equal(HttpStatusCode.Redirect, signInResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, selectionPage.StatusCode);
        Assert.NotNull(selectionPage.Headers.Location);
        Assert.Equal("/account/access-denied", selectionPage.Headers.Location.AbsolutePath, ignoreCase: true);
    }

    [Fact]
    public async Task GetSelectionDetails_WhenBuyerRequestsEmptyIdentifier_ReturnsSafeNotFound()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        await SignInAsync(client, "buyer-a");
        var response = await client.GetAsync("/selections/00000000-0000-0000-0000-000000000000");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("buyer-a", body, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", body, StringComparison.Ordinal);
    }

    private async Task<HttpResponseMessage> SignInAsync(HttpClient client, string userId)
    {
        var loginPage = await client.GetAsync("/account/login?returnUrl=%2Fselections%2Fnew");
        var loginPageHtml = await loginPage.Content.ReadAsStringAsync();
        var antiForgeryToken = ExtractAntiForgeryToken(loginPageHtml);

        Assert.Equal(HttpStatusCode.OK, loginPage.StatusCode);

        return await client.PostAsync(
            "/account/login?returnUrl=%2Fselections%2Fnew",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.UserId"] = userId,
                ["Input.Password"] = factory.FixturePassword,
                ["__RequestVerificationToken"] = antiForgeryToken
            }));
    }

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
