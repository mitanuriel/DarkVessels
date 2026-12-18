using System.Net;
using System.Text.RegularExpressions;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Checkout;

public sealed class OrderDetailsTests(CheckoutWebFactory factory) : IClassFixture<CheckoutWebFactory>
{
    private static readonly Guid OrderId = Guid.Parse("12a91fe4-fd00-46e1-b7d2-bd2e9b12614c");

    [Fact]
    public async Task GetOrder_WhenReadServiceReturnsVisibleQueuedOrder_RendersSafeSimulatedStatus()
    {
        factory.ResetCheckoutServices();
        factory.OrderReadService.Result = CreateOrder();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", OrderPath());

        var response = await client.GetAsync(OrderPath());
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["order-read"], factory.CallSequence);
        var request = Assert.Single(factory.OrderReadService.Requests);
        Assert.Equal(OrderId, request.OrderId);
        Assert.Equal("buyer-a", request.Requester.UserId);
        Assert.Contains("id=\"order-fulfilment-status\">Queued", html, StringComparison.Ordinal);
        Assert.Contains("order-progress.js", html, StringComparison.Ordinal);
        Assert.Contains("Refresh status", html, StringComparison.Ordinal);
        Assert.Contains("fixture-s1-dk-002", html, StringComparison.Ordinal);
        Assert.Contains("DKK 1250.00", html, StringComparison.Ordinal);
        Assert.Contains("No real payment was taken.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", html, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", html, StringComparison.Ordinal);
        Assert.DoesNotContain("checkout-confirmation", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetOrder_WhenReadServiceReturnsNoVisibleOrder_ReturnsSafeNotFound()
    {
        factory.ResetCheckoutServices();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", OrderPath());

        var response = await client.GetAsync(OrderPath());
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(["order-read"], factory.CallSequence);
        Assert.DoesNotContain("fixture-s1-dk-002", html, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetOrder_WhenReadServiceReturnsVisibleFailedOrder_RendersTerminalFailedStatus()
    {
        factory.ResetCheckoutServices();
        factory.OrderReadService.Result = CreateFailedOrder();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", OrderPath());

        var response = await client.GetAsync(OrderPath());
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["order-read"], factory.CallSequence);
        Assert.Contains("id=\"order-fulfilment-status\">Failed", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"order-fulfilment-status\">Queued", html, StringComparison.Ordinal);
        Assert.Contains("could not complete", html, StringComparison.Ordinal);
        Assert.DoesNotContain("order-progress.js", html, StringComparison.Ordinal);
        Assert.DoesNotContain("source_request_timed_out", html, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", html, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetOrder_WhenAnOperationalUsabilityCheckExists_ShowsItsStatusToAuthorisedUsersButOnlyOffersTheAnalystRouteToAnAnalyst()
    {
        factory.ResetCheckoutServices();
        var order = CreateFailedOrder();
        order.RecordOperationalReview(OperationalReview.Record(
            reviewerUserId: "analyst-a",
            reviewedAtUtc: new DateTimeOffset(2026, 11, 17, 12, 30, 0, TimeSpan.Zero),
            status: OperationalReviewStatus.RequiresFollowUp));
        factory.OrderReadService.Result = order;
        using var buyerClient = CreateNoRedirectClient();
        await SignInAsync(buyerClient, "buyer-a", OrderPath());

        var buyerResponse = await buyerClient.GetAsync(OrderPath());
        var buyerHtml = await buyerResponse.Content.ReadAsStringAsync();

        using var analystClient = CreateNoRedirectClient();
        await SignInAsync(analystClient, "analyst-a", OrderPath());
        var analystResponse = await analystClient.GetAsync(OrderPath());
        var analystHtml = await analystResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, buyerResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, analystResponse.StatusCode);
        Assert.Contains("id=\"order-operational-review-status\"", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("Requires follow-up", buyerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"order-operational-review\"", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"order-operational-review-status\"", analystHtml, StringComparison.Ordinal);
        Assert.Contains("Requires follow-up", analystHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"order-operational-review\"", analystHtml, StringComparison.Ordinal);
        Assert.Contains($"href=\"/orders/{OrderId:D}/operational-review\"", analystHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("analyst-a", buyerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("analyst-a", analystHtml, StringComparison.Ordinal);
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

    private static PurchaseOrder CreateOrder() => PurchaseOrder.Create(
        id: OrderId,
        confirmation: new CheckoutConfirmation(
            ConfirmationId: Guid.Parse("09f3e18b-1d22-4dc8-a9f2-b51fd3cb575a"),
            SelectionId: Guid.Parse("80a5e635-c25c-4ba5-9eb2-6db9f1e0f2a5"),
            SelectedOfferId: "offer-fixture-s1-002"),
        ownerUserId: "buyer-a",
        organisationId: "org-alpha",
        selectedOffer: new SelectedOfferSnapshot(
            SourceMode: "fixture",
            OfferId: "offer-fixture-s1-002",
            Collection: "sentinel-1",
            AcquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
            SourceIdentifier: "fixture-s1-dk-002",
            SpatialContext: new OfferSpatialContext(10.02, 56, 10.03, 56.01),
            SimulatedQuote: new SimulatedQuote(
                Currency: "DKK",
                Amount: 1250m,
                Label: "Simulated quote — no payment is taken"),
            FixtureOutcomeId: "outcome-success-s1"),
        investigationId: Guid.Parse("b8b99257-429c-4ccc-a1bc-ae3d83779ebc"),
        correlationId: Guid.Parse("c4c3b3d5-0f96-49da-9cc0-181a4f97d194"),
        timeProvider: new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 17, 14, 0, TimeSpan.Zero)));

    private static PurchaseOrder CreateFailedOrder()
    {
        var order = CreateOrder();
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 11, 17, 15, 0, TimeSpan.Zero);
        order.Investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        order.Investigation.MarkFailed(
            new FixedTimeProvider(acquiringAtUtc.AddSeconds(3)),
            failureCategory: "timeout",
            safeMessageCode: "source_request_timed_out");
        return order;
    }

    private static string OrderPath() => $"/orders/{OrderId:D}";

    private static string ExtractHiddenInput(string html, string inputName)
    {
        var match = Regex.Match(
            html,
            $"<input[^>]*name=\"{Regex.Escape(inputName)}\"[^>]*value=\"(?<value>[^\"]+)\"",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        Assert.True(match.Success, $"Expected a hidden '{inputName}' input.");
        return WebUtility.HtmlDecode(match.Groups["value"].Value);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
