using System.Net;
using System.Text.RegularExpressions;
using DarkVessels.Domain.Investigations;
using DarkVessels.Web.IntegrationTests.Selections;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Checkout;

[Collection("WebPostGIS")]
public sealed class CheckoutPostGisTests(PostGisCheckoutWebFactory factory)
    : IClassFixture<PostGisCheckoutWebFactory>
{
    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task GetCheckout_WhenVisibleOfferExists_DoesNotPersistAnOrderOrInvestigationBeforeConfirmation()
    {
        await factory.ResetCheckoutSelectionsAsync();
        using var client = CreateNoRedirectClient();
        var checkoutPath = CheckoutPath(PostGisCheckoutWebFactory.CheckoutSelectionId, "offer-fixture-s1-001");
        await SignInAsync(client, "buyer-a", checkoutPath);

        var response = await client.GetAsync(checkoutPath);
        var html = await response.Content.ReadAsStringAsync();
        var orders = await factory.GetPurchaseOrdersAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(orders);
        Assert.Contains("id=\"purchase-data\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"purchase-back\"", html, StringComparison.Ordinal);
        Assert.Contains("This is a fixture demonstration. No real payment is taken. Confirming creates a demonstration order.", html, StringComparison.Ordinal);
        Assert.Contains("Confirm purchase", html, StringComparison.Ordinal);
        Assert.Contains("name=\"ConfirmationEnvelope\"", html, StringComparison.Ordinal);
    }

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task PostCheckout_WhenFixtureOfferIsVisible_PersistsOneOrderAndQueuedInvestigationThenRedirectsToMyOrders()
    {
        await factory.ResetCheckoutSelectionsAsync();
        using var client = CreateNoRedirectClient();
        var checkoutPath = CheckoutPath(PostGisCheckoutWebFactory.CheckoutSelectionId, "offer-fixture-s1-001");
        await SignInAsync(client, "buyer-a", checkoutPath);

        var checkoutPage = await client.GetAsync(checkoutPath);
        var checkoutHtml = await checkoutPage.Content.ReadAsStringAsync();
        var envelope = ExtractHiddenInput(checkoutHtml, "ConfirmationEnvelope");
        var antiForgeryToken = ExtractHiddenInput(checkoutHtml, "__RequestVerificationToken");

        var firstConfirmation = await PostConfirmationAsync(client, checkoutPath, envelope, antiForgeryToken);
        var repeatedConfirmation = await PostConfirmationAsync(client, checkoutPath, envelope, antiForgeryToken);
        var orders = await factory.GetPurchaseOrdersAsync();
        var order = Assert.Single(orders);

        Assert.Equal(HttpStatusCode.OK, checkoutPage.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, firstConfirmation.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, repeatedConfirmation.StatusCode);
        Assert.Equal("/orders", firstConfirmation.Headers.Location?.OriginalString);
        Assert.Equal(firstConfirmation.Headers.Location?.OriginalString, repeatedConfirmation.Headers.Location?.OriginalString);
        Assert.Equal(PostGisCheckoutWebFactory.CheckoutSelectionId, order.SelectionId);
        Assert.Equal("buyer-a", order.OwnerUserId);
        Assert.Equal("org-alpha", order.OrganisationId);
        Assert.Equal("offer-fixture-s1-001", order.SelectedOffer.OfferId);
        Assert.Equal("fixture-s1-dk-001", order.SelectedOffer.SourceIdentifier);
        Assert.Equal(InvestigationState.Queued, order.Investigation.State);

        using var laterSession = CreateNoRedirectClient();
        await SignInAsync(laterSession, "buyer-a", "/orders");
        var ordersPage = await laterSession.GetAsync("/orders");
        var ordersHtml = await ordersPage.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, ordersPage.StatusCode);
        Assert.Contains($"href=\"/orders/{order.Id:D}\"", ordersHtml, StringComparison.Ordinal);
        Assert.Contains("Queued", ordersHtml, StringComparison.Ordinal);

        var orderPage = await laterSession.GetAsync($"/orders/{order.Id:D}");
        var orderHtml = await orderPage.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, orderPage.StatusCode);
        Assert.Contains("id=\"order-fulfilment-status\">Queued", orderHtml, StringComparison.Ordinal);
        Assert.Contains("fixture-s1-dk-001", orderHtml, StringComparison.Ordinal);
        Assert.Contains("DKK 1250.00", orderHtml, StringComparison.Ordinal);
        Assert.Contains("No real payment was taken.", orderHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", orderHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", orderHtml, StringComparison.Ordinal);
    }

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task GetCheckout_WhenNoFixtureOfferMatches_ReturnsSafeNotFoundAndCreatesNoOrderOrInvestigation()
    {
        await factory.ResetCheckoutSelectionsAsync();
        using var client = CreateNoRedirectClient();
        var checkoutPath = CheckoutPath(PostGisCheckoutWebFactory.NoOfferSelectionId, "offer-fixture-s1-001");
        await SignInAsync(client, "buyer-a", checkoutPath);

        var response = await client.GetAsync(checkoutPath);
        var body = await response.Content.ReadAsStringAsync();
        var orders = await factory.GetPurchaseOrdersAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(orders);
        Assert.DoesNotContain("fixture-s1-dk-001", body, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", body, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", body, StringComparison.Ordinal);
    }

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task GetCheckout_WhenBuyerCannotSeeTheSelection_ReturnsSafeNotFoundAndCreatesNoOrderOrInvestigation()
    {
        await factory.ResetCheckoutSelectionsAsync();
        using var client = CreateNoRedirectClient();
        var checkoutPath = CheckoutPath(PostGisCheckoutWebFactory.CheckoutSelectionId, "offer-fixture-s1-001");
        await SignInAsync(client, "buyer-b", checkoutPath);

        var response = await client.GetAsync(checkoutPath);
        var body = await response.Content.ReadAsStringAsync();
        var orders = await factory.GetPurchaseOrdersAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(orders);
        Assert.DoesNotContain("fixture-s1-dk-001", body, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", body, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", body, StringComparison.Ordinal);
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

    private static Task<HttpResponseMessage> PostConfirmationAsync(
        HttpClient client,
        string checkoutPath,
        string envelope,
        string antiForgeryToken) => client.PostAsync(
        checkoutPath,
        new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["ConfirmationEnvelope"] = envelope,
            ["__RequestVerificationToken"] = antiForgeryToken
        }));

    private static string CheckoutPath(Guid selectionId, string offerId) =>
        $"/selections/{selectionId:D}/purchase?offerId={Uri.EscapeDataString(offerId)}";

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
