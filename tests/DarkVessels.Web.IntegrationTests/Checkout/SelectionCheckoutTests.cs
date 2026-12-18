using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Checkout;

public sealed class SelectionCheckoutTests(CheckoutWebFactory factory) : IClassFixture<CheckoutWebFactory>
{
    private static readonly Guid FixtureSelectionId = Guid.Parse("80a5e635-c25c-4ba5-9eb2-6db9f1e0f2a5");
    private static readonly Guid ConfirmedOrderId = Guid.Parse("12a91fe4-fd00-46e1-b7d2-bd2e9b12614c");

    [Fact]
    public async Task GetCheckout_WhenVisibleFixtureOfferExists_RendersSimulatedContextAndDoesNotCreateWork()
    {
        factory.ResetCheckoutServices();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", CheckoutPath());

        var response = await client.GetAsync(CheckoutPath());
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["read", "discover", "protect"], factory.CallSequence);
        Assert.Empty(factory.CheckoutService.Confirmations);
        Assert.Contains("id=\"purchase-data\"", html, StringComparison.Ordinal);
        Assert.Contains("Sentinel-1", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("fixture-s1-dk-002", html, StringComparison.Ordinal);
        Assert.Contains("DKK 1250.00", html, StringComparison.Ordinal);
        Assert.Contains("This is a fixture demonstration. No real payment is taken. Confirming creates a demonstration order.", html, StringComparison.Ordinal);
        Assert.Contains("Confirm purchase", html, StringComparison.Ordinal);
        Assert.Contains("Back to new request", html, StringComparison.Ordinal);
        Assert.Contains("West 10.0000", html, StringComparison.Ordinal);
        Assert.Contains("name=\"ConfirmationEnvelope\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("selection-valid-both", html, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", html, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetCheckout_WhenNoDiscoveredFixtureOfferIsAvailable_ReturnsSafeNotFoundWithoutConfirmation()
    {
        factory.ResetCheckoutServices();
        factory.OfferDiscoveryService.UseNoOffers();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", CheckoutPath());

        var response = await client.GetAsync(CheckoutPath());
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(["read", "discover"], factory.CallSequence);
        Assert.Empty(factory.EnvelopeProtector.ProtectedConfirmations);
        Assert.Empty(factory.CheckoutService.Confirmations);
        Assert.DoesNotContain("This is a fixture demonstration. No real payment is taken. Confirming creates a demonstration order.", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetCheckout_WhenSelectionIsNotVisible_DoesNotDiscoverOrCreateAConfirmation()
    {
        factory.ResetCheckoutServices();
        factory.ReadService.ReturnNoVisibleSelection();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", CheckoutPath());

        var response = await client.GetAsync(CheckoutPath());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(["read"], factory.CallSequence);
        Assert.Empty(factory.OfferDiscoveryService.DiscoveredSelections);
        Assert.Empty(factory.EnvelopeProtector.ProtectedConfirmations);
        Assert.Empty(factory.CheckoutService.Confirmations);
    }

    [Fact]
    public async Task PostCheckout_WhenProtectedConfirmationIsValid_UsesTheDurableBoundaryAndRedirectsToConfirmedOrder()
    {
        factory.ResetCheckoutServices();
        factory.CheckoutService.Result = DarkVessels.Infrastructure.Checkout.CheckoutConfirmationResult.Confirmed(ConfirmedOrderId);
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", CheckoutPath());
        var checkoutPage = await client.GetAsync(CheckoutPath());
        var checkoutHtml = await checkoutPage.Content.ReadAsStringAsync();
        var envelope = ExtractHiddenInput(checkoutHtml, "ConfirmationEnvelope");
        var antiForgeryToken = ExtractHiddenInput(checkoutHtml, "__RequestVerificationToken");

        var response = await client.PostAsync(
            CheckoutPath(),
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["ConfirmationEnvelope"] = envelope,
                ["__RequestVerificationToken"] = antiForgeryToken
            }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal($"/orders/{ConfirmedOrderId:D}", response.Headers.Location.OriginalString);
        Assert.Equal(["read", "discover", "protect", "unprotect", "confirm"], factory.CallSequence);
        var confirmation = Assert.Single(factory.CheckoutService.Confirmations);
        Assert.Equal(FixtureSelectionId, confirmation.Confirmation.SelectionId);
        Assert.Equal("offer-fixture-s1-002", confirmation.Confirmation.SelectedOfferId);
        Assert.Equal("buyer-a", confirmation.Requester.UserId);
    }

    [Fact]
    public async Task PostCheckout_WhenConfirmationEnvelopeIsTampered_DoesNotInvokeTheDurableBoundary()
    {
        factory.ResetCheckoutServices();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", CheckoutPath());
        var checkoutPage = await client.GetAsync(CheckoutPath());
        var checkoutHtml = await checkoutPage.Content.ReadAsStringAsync();
        var antiForgeryToken = ExtractHiddenInput(checkoutHtml, "__RequestVerificationToken");

        var response = await client.PostAsync(
            CheckoutPath(),
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["ConfirmationEnvelope"] = "tampered-envelope",
                ["__RequestVerificationToken"] = antiForgeryToken
            }));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(["read", "discover", "protect", "unprotect"], factory.CallSequence);
        Assert.Empty(factory.CheckoutService.Confirmations);
    }

    [Fact]
    public async Task PostCheckout_WhenEnvelopeWasIssuedToAnotherSignedInUser_DoesNotInvokeTheDurableBoundary()
    {
        factory.ResetCheckoutServices();
        using var buyerAClient = CreateNoRedirectClient();
        await SignInAsync(buyerAClient, "buyer-a", CheckoutPath());
        var buyerACheckout = await buyerAClient.GetAsync(CheckoutPath());
        var buyerAHtml = await buyerACheckout.Content.ReadAsStringAsync();
        var buyerAEnvelope = ExtractHiddenInput(buyerAHtml, "ConfirmationEnvelope");

        using var buyerBClient = CreateNoRedirectClient();
        await SignInAsync(buyerBClient, "buyer-b", "/selections/new");
        var selectionPage = await buyerBClient.GetAsync("/selections/new");
        var buyerBAntiForgeryToken = ExtractHiddenInput(
            await selectionPage.Content.ReadAsStringAsync(),
            "__RequestVerificationToken");

        var response = await buyerBClient.PostAsync(
            CheckoutPath(),
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["ConfirmationEnvelope"] = buyerAEnvelope,
                ["__RequestVerificationToken"] = buyerBAntiForgeryToken
            }));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(["read", "discover", "protect", "unprotect"], factory.CallSequence);
        Assert.Empty(factory.CheckoutService.Confirmations);
    }

    [Fact]
    public async Task PostCheckout_WhenEnvelopeSelectionDoesNotMatchRoute_DoesNotInvokeTheDurableBoundary()
    {
        factory.ResetCheckoutServices();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", CheckoutPath());
        var checkoutPage = await client.GetAsync(CheckoutPath());
        var checkoutHtml = await checkoutPage.Content.ReadAsStringAsync();
        var envelope = ExtractHiddenInput(checkoutHtml, "ConfirmationEnvelope");
        var antiForgeryToken = ExtractHiddenInput(checkoutHtml, "__RequestVerificationToken");

        var response = await client.PostAsync(
            "/selections/018aa2e8-0810-45a1-b2e7-0e90d4e8d853/purchase?offerId=offer-fixture-s1-002",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["ConfirmationEnvelope"] = envelope,
                ["__RequestVerificationToken"] = antiForgeryToken
            }));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(["read", "discover", "protect", "unprotect"], factory.CallSequence);
        Assert.Empty(factory.CheckoutService.Confirmations);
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
        Assert.NotNull(response.Headers.Location);
        Assert.Equal(returnUrl, response.Headers.Location.OriginalString);
    }

    private static string CheckoutPath() =>
        $"/selections/{FixtureSelectionId:D}/purchase?offerId=offer-fixture-s1-002";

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
