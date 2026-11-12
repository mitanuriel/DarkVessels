using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Selections;

public sealed class SelectionOfferReviewTests(SelectionReviewWebFactory factory)
    : IClassFixture<SelectionReviewWebFactory>
{
    private static readonly Guid FixtureSelectionId = Guid.Parse("80a5e635-c25c-4ba5-9eb2-6db9f1e0f2a5");

    [Fact]
    public async Task GetDetails_WhenVisibleSelectionHasFixtureOffers_RendersSafeCatalogueContextAfterTheRead()
    {
        factory.ResetReviewServices();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", FixtureSelectionId);

        var response = await client.GetAsync(DetailsPath(FixtureSelectionId));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["read", "discover"], factory.CallSequence);
        Assert.Same(factory.ReadService.Selection, Assert.Single(factory.OfferDiscoveryService.DiscoveredSelections));
        Assert.Contains("id=\"fixture-offers\"", html, StringComparison.Ordinal);
        Assert.Contains("Data option", html, StringComparison.Ordinal);
        Assert.Contains("sentinel-1", html, StringComparison.Ordinal);
        Assert.Contains("2024-09-17 05:43 UTC", html, StringComparison.Ordinal);
        Assert.Contains("fixture-s1-dk-002", html, StringComparison.Ordinal);
        Assert.Contains("10.0200", html, StringComparison.Ordinal);
        Assert.Contains("56.0100", html, StringComparison.Ordinal);
        Assert.DoesNotContain("selection-valid-both", html, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", html, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", html, StringComparison.Ordinal);
        Assert.Contains("Available data", html, StringComparison.Ordinal);
        Assert.Contains("No order has been created yet.", html, StringComparison.Ordinal);
        Assert.Contains("Purchase data", html, StringComparison.Ordinal);
        Assert.Contains("offerId=offer-fixture-s1-002", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetDetails_WhenVisibleSelectionHasNoFixtureOffers_RendersNoOfferStateWithoutCheckout()
    {
        factory.ResetReviewServices();
        factory.OfferDiscoveryService.UseNoOffers();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", FixtureSelectionId);

        var response = await client.GetAsync(DetailsPath(FixtureSelectionId));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["read", "discover"], factory.CallSequence);
        Assert.Contains("id=\"selection-no-offers\"", html, StringComparison.Ordinal);
        Assert.Contains("No data matches this selection. No order has been created.", html, StringComparison.Ordinal);
        Assert.Contains("Change the request", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"fixture-offers\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("checkout", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetDetails_WhenFixtureSourceIdentifierContainsMarkup_EncodesItAsText()
    {
        factory.ResetReviewServices();
        factory.OfferDiscoveryService.UseOfferSourceIdentifier("<script>unexpected()</script>");
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", FixtureSelectionId);

        var response = await client.GetAsync(DetailsPath(FixtureSelectionId));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("&lt;script&gt;unexpected()&lt;/script&gt;", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<script>unexpected()</script>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetDetails_WhenSelectionIsNotVisible_DoesNotInvokeOfferDiscovery()
    {
        factory.ResetReviewServices();
        factory.ReadService.ReturnNoVisibleSelection();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", FixtureSelectionId);

        var response = await client.GetAsync(DetailsPath(FixtureSelectionId));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(["read"], factory.CallSequence);
        Assert.Empty(factory.OfferDiscoveryService.DiscoveredSelections);
        Assert.DoesNotContain("fixture-s1-dk-002", html, StringComparison.Ordinal);
        Assert.DoesNotContain("selection-valid-both", html, StringComparison.Ordinal);
    }

    private HttpClient CreateNoRedirectClient() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false
    });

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
