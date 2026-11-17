using System.Net;
using System.Text.RegularExpressions;
using DarkVessels.Web.IntegrationTests.Checkout;
using DarkVessels.Web.IntegrationTests.Selections;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Performance;

[Collection("WebPostGIS")]
public sealed class PerformanceEvidencePostGisTests(PostGisCheckoutWebFactory factory)
    : IClassFixture<PostGisCheckoutWebFactory>
{
    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task GetPerformanceEvidence_WhenBuyerOrSameOrganisationAnalystReadsLiveRun_ShowsMeasuredAndUnavailableValuesWithBounds()
    {
        await PostGisCheckoutWebFactory.ResetLiveResultAsync();
        using var buyerClient = CreateNoRedirectClient();
        using var analystClient = CreateNoRedirectClient();
        using var unownedBuyerClient = CreateNoRedirectClient();
        await SignInAsync(buyerClient, "buyer-a", "/performance");
        await SignInAsync(analystClient, "analyst-a", "/performance");
        await SignInAsync(unownedBuyerClient, "buyer-c", "/performance");

        var buyerResponse = await buyerClient.GetAsync("/performance");
        var analystResponse = await analystClient.GetAsync("/performance");
        var unownedResponse = await unownedBuyerClient.GetAsync("/performance");
        var buyerHtml = await buyerResponse.Content.ReadAsStringAsync();
        var analystHtml = await analystResponse.Content.ReadAsStringAsync();
        var unownedHtml = await unownedResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, buyerResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, analystResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, unownedResponse.StatusCode);
        Assert.Contains("id=\"performance-evidence-table\"", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("<strong>live</strong> · sentinel-1", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("842 ms", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("3000 ms", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("60000 ms", buyerHtml, StringComparison.Ordinal);
        Assert.Matches(@"<dt>Automatic retries</dt>\s*<dd>0</dd>", buyerHtml);
        Assert.Contains("28668", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("preview max 256", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("2097152 bytes", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("Unavailable", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("AOI W 10.0000, S 56.0000, E 10.0100, N 56.0100", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("<strong>live</strong> · sentinel-1", analystHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"performance-evidence-empty\"", unownedHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("<strong>live</strong> · sentinel-1", unownedHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", buyerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", buyerHtml, StringComparison.Ordinal);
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

    private static string ExtractHiddenInput(string html, string inputName)
    {
        var match = Regex.Match(
            html,
            $"<input[^>]*name=\"{Regex.Escape(inputName)}\"[^>]*value=\"(?<value>[^\"]+)\"",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        Assert.True(match.Success, $"Expected a hidden '{inputName}' input.");
        return WebUtility.HtmlDecode(match.Groups["value"].Value);
    }
}
