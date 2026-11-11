using System.Net;
using System.Text.RegularExpressions;
using DarkVessels.Web.IntegrationTests.Checkout;
using DarkVessels.Web.IntegrationTests.Selections;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Operations;

[Collection("WebPostGIS")]
public sealed class OperationalRecordDetailsPostGisTests(PostGisCheckoutWebFactory factory)
    : IClassFixture<PostGisCheckoutWebFactory>
{
    private static readonly Guid UnknownCorrelationId = Guid.Parse("c3fcbfdd-4825-4374-8cc6-7b40e26fb0a1");

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task GetOperationalRecord_WhenPlatformOperatorReadsKnownCorrelation_RendersOnlyTheSafeTimeline()
    {
        await PostGisCheckoutWebFactory.ResetFailedOrderAsync();
        using var client = CreateNoRedirectClient();
        var path = OperationalRecordPath(PostGisCheckoutWebFactory.FailedOrderCorrelationId);
        await SignInAsync(client, "operator-a", path);

        var response = await client.GetAsync(path);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("id=\"operational-record\"", html, StringComparison.Ordinal);
        Assert.Contains(PostGisCheckoutWebFactory.FailedOrderCorrelationId.ToString(), html, StringComparison.Ordinal);
        Assert.Contains("Queued", html, StringComparison.Ordinal);
        Assert.Contains("Acquiring", html, StringComparison.Ordinal);
        Assert.Contains("Failed", html, StringComparison.Ordinal);
        Assert.Contains("fixture", html, StringComparison.Ordinal);
        Assert.Contains("timeout", html, StringComparison.Ordinal);
        Assert.Contains("source_request_timed_out", html, StringComparison.Ordinal);
        Assert.Contains("The source request timed out.", html, StringComparison.Ordinal);
        Assert.Contains("2026-11-11 17:14:00 UTC", html, StringComparison.Ordinal);
        Assert.Contains("2026-11-11 17:15:00 UTC", html, StringComparison.Ordinal);
        Assert.Contains("2026-11-11 17:15:03 UTC", html, StringComparison.Ordinal);

        Assert.DoesNotContain(PostGisCheckoutWebFactory.FailedOrderId.ToString(), html, StringComparison.Ordinal);
        Assert.DoesNotContain("b509e2a0-e5c1-40b8-a00f-a5783c40a7c5", html, StringComparison.Ordinal);
        Assert.DoesNotContain(PostGisCheckoutWebFactory.CheckoutSelectionId.ToString(), html, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", html, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", html, StringComparison.Ordinal);
        Assert.DoesNotContain("offer-fixture-s1-failure-timeout", html, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture-s1-failure-timeout", html, StringComparison.Ordinal);
        Assert.DoesNotContain("failure-timeout", html, StringComparison.Ordinal);
        Assert.DoesNotContain("1200.00", html, StringComparison.Ordinal);
        Assert.DoesNotContain("10.00", html, StringComparison.Ordinal);
        Assert.DoesNotContain("56.00", html, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture://", html, StringComparison.Ordinal);
        Assert.DoesNotContain("TEST_SECRET_SENTINEL_6F2B", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Authorization", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Copernicus__ClientSecret", html, StringComparison.Ordinal);
        Assert.DoesNotContain("ConnectionStrings__DarkVessels", html, StringComparison.Ordinal);
    }

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task GetOperationalRecord_WhenUnauthorisedOrUnknown_UsesTheCorrectSafeBoundary()
    {
        await PostGisCheckoutWebFactory.ResetFailedOrderAsync();
        var knownPath = OperationalRecordPath(PostGisCheckoutWebFactory.FailedOrderCorrelationId);
        using var anonymousClient = CreateNoRedirectClient();
        using var buyerClient = CreateNoRedirectClient();
        using var analystClient = CreateNoRedirectClient();
        using var operatorClient = CreateNoRedirectClient();
        await SignInAsync(buyerClient, "buyer-a", knownPath);
        await SignInAsync(analystClient, "analyst-a", knownPath);
        await SignInAsync(operatorClient, "operator-a", OperationalRecordPath(UnknownCorrelationId));

        var anonymousResponse = await anonymousClient.GetAsync(knownPath);
        var buyerResponse = await buyerClient.GetAsync(knownPath);
        var analystResponse = await analystClient.GetAsync(knownPath);
        var unknownResponse = await operatorClient.GetAsync(OperationalRecordPath(UnknownCorrelationId));
        var unknownBody = await unknownResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Redirect, anonymousResponse.StatusCode);
        Assert.Equal("/account/login", anonymousResponse.Headers.Location?.AbsolutePath, ignoreCase: true);
        Assert.Equal(HttpStatusCode.Redirect, buyerResponse.StatusCode);
        Assert.Equal("/account/access-denied", buyerResponse.Headers.Location?.AbsolutePath, ignoreCase: true);
        Assert.Equal(HttpStatusCode.Redirect, analystResponse.StatusCode);
        Assert.Equal("/account/access-denied", analystResponse.Headers.Location?.AbsolutePath, ignoreCase: true);
        Assert.Equal(HttpStatusCode.NotFound, unknownResponse.StatusCode);
        Assert.DoesNotContain(PostGisCheckoutWebFactory.FailedOrderId.ToString(), unknownBody, StringComparison.Ordinal);
        Assert.DoesNotContain("timeout", unknownBody, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", unknownBody, StringComparison.Ordinal);
    }

    private HttpClient CreateNoRedirectClient() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false
    });

    private async Task SignInAsync(HttpClient client, string userId, string returnUrl)
    {
        var loginPage = await client.GetAsync($"/account/login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        var antiForgeryToken = ExtractHiddenInput(await loginPage.Content.ReadAsStringAsync(), "__RequestVerificationToken");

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

    private static string OperationalRecordPath(Guid correlationId) => $"/operations/{correlationId:D}";

    private static string ExtractHiddenInput(string html, string name)
    {
        var match = Regex.Match(
            html,
            $"<input[^>]*name=\"{Regex.Escape(name)}\"[^>]*value=\"(?<value>[^\"]+)\"",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        Assert.True(match.Success, $"Expected hidden input '{name}'.");
        return WebUtility.HtmlDecode(match.Groups["value"].Value);
    }
}
