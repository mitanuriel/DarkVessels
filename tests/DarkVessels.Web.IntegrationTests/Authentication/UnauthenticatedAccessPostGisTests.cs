using System.Net;
using System.Text.RegularExpressions;
using DarkVessels.Web.IntegrationTests.Checkout;
using DarkVessels.Web.IntegrationTests.Selections;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Authentication;

[Collection("WebPostGIS")]
public sealed class UnauthenticatedAccessPostGisTests(PostGisCheckoutWebFactory factory)
    : IClassFixture<PostGisCheckoutWebFactory>
{
    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task ProtectedActions_WhenAnonymous_AreChallengedWithoutChangingPersistedRecords()
    {
        await PostGisCheckoutWebFactory.ResetCompletedResultAsync();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var countsBefore = await factory.GetPersistedRecordCountsAsync();
        var antiForgeryToken = await GetAntiForgeryTokenAsync(client);
        var checkoutPath = CheckoutPath(
            PostGisCheckoutWebFactory.CheckoutSelectionId,
            "offer-fixture-s1-001");

        var createResponse = await client.PostAsync(
            "/selections/new?handler=create",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>(
                    "Input.AoiGeoJson",
                    WebSelectionFixtureLoader.LoadGeometry("selection-valid-both")),
                new KeyValuePair<string, string>("Input.StartDate", "2024-09-09"),
                new KeyValuePair<string, string>("Input.EndDate", "2024-10-09"),
                new KeyValuePair<string, string>("Input.Collections", "sentinel-1"),
                new KeyValuePair<string, string>("__RequestVerificationToken", antiForgeryToken)
            ]));
        var checkoutResponse = await client.PostAsync(
            checkoutPath,
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("ConfirmationEnvelope", "invalid-anonymous-confirmation"),
                new KeyValuePair<string, string>("__RequestVerificationToken", antiForgeryToken)
            ]));
        var orderResponse = await client.GetAsync(OrderPath(PostGisCheckoutWebFactory.CompletedResultOrderId));
        var resultResponse = await client.GetAsync(ResultPath(PostGisCheckoutWebFactory.CompletedResultOrderId));

        AssertChallenge(createResponse);
        AssertChallenge(checkoutResponse);
        AssertChallenge(orderResponse);
        AssertChallenge(resultResponse);
        Assert.Equal(countsBefore, await factory.GetPersistedRecordCountsAsync());
    }

    private static void AssertChallenge(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("/account/login", response.Headers.Location.AbsolutePath, ignoreCase: true);
    }

    private static async Task<string> GetAntiForgeryTokenAsync(HttpClient client)
    {
        var response = await client.GetAsync("/account/login");
        var html = await response.Content.ReadAsStringAsync();
        var match = Regex.Match(
            html,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"(?<token>[^\"]+)\"",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(match.Success, "Expected the login form to include an anti-forgery token.");
        return WebUtility.HtmlDecode(match.Groups["token"].Value);
    }

    private static string CheckoutPath(Guid selectionId, string offerId) =>
        $"/selections/{selectionId:D}/purchase?offerId={Uri.EscapeDataString(offerId)}";

    private static string OrderPath(Guid orderId) => $"/orders/{orderId:D}";

    private static string ResultPath(Guid orderId) => $"/results/{orderId:D}";
}
