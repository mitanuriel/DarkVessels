using System.Net;
using System.Text.RegularExpressions;
using DarkVessels.Domain.Access;
using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Orders;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Checkout;

public sealed class OrderIndexTests(CheckoutWebFactory factory) : IClassFixture<CheckoutWebFactory>
{
    private static readonly Guid VisibleOrderId = Guid.Parse("1bb5c952-8f87-4b01-9268-4be8597d5c98");
    private static readonly Guid OtherVisibleOrderId = Guid.Parse("2c1b69c1-4eaf-499b-8511-a339deff1a07");

    [Fact]
    public async Task GetOrders_WhenBuyerIsAuthenticated_RendersOnlySafeOrderSummaries()
    {
        factory.ResetCheckoutServices();
        factory.OrderReadService.ListResult =
        [
            CreateSummary(VisibleOrderId, InvestigationState.Queued, "sentinel-1")
        ];
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", "/orders");

        var response = await client.GetAsync("/orders");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var request = Assert.Single(factory.OrderReadService.ListRequests);
        Assert.Equal(new RequestingUser("buyer-a", "org-alpha", PlatformRole.Buyer), request.Requester);
        Assert.Contains("My orders", html, StringComparison.Ordinal);
        Assert.Contains($"href=\"/orders/{VisibleOrderId:D}\"", html, StringComparison.Ordinal);
        Assert.Contains("Queued", html, StringComparison.Ordinal);
        Assert.Contains("sentinel-1", html, StringComparison.Ordinal);
        Assert.Contains("Fixture demonstration", html, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", html, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", html, StringComparison.Ordinal);
        Assert.DoesNotContain("checkout-confirmation", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("correlation", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("fixture-s1-dk-002", html, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture://", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetOrders_WhenMaritimeAnalystIsAuthenticated_UsesTrustedOrganisationScope()
    {
        factory.ResetCheckoutServices();
        factory.OrderReadService.ListResult =
        [
            CreateSummary(VisibleOrderId, InvestigationState.Queued, "sentinel-1"),
            CreateSummary(OtherVisibleOrderId, InvestigationState.Succeeded, "sentinel-2")
        ];
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "analyst-a", "/orders");

        var response = await client.GetAsync("/orders");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var request = Assert.Single(factory.OrderReadService.ListRequests);
        Assert.Equal(new RequestingUser("analyst-a", "org-alpha", PlatformRole.MaritimeAnalyst), request.Requester);
        Assert.Contains("Organisation orders", html, StringComparison.Ordinal);
        Assert.Contains($"href=\"/orders/{VisibleOrderId:D}\"", html, StringComparison.Ordinal);
        Assert.Contains($"href=\"/orders/{OtherVisibleOrderId:D}\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("analyst-a", html, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetOrders_WhenNoVisibleOrdersExist_RendersAHelpfulSafeEmptyState()
    {
        factory.ResetCheckoutServices();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", "/orders");

        var response = await client.GetAsync("/orders");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(factory.OrderReadService.ListRequests);
        Assert.Contains("No orders are available yet.", html, StringComparison.Ordinal);
        Assert.Contains("After you confirm a purchase, it will appear here.", html, StringComparison.Ordinal);
        Assert.Contains("id=\"orders-empty-state-new-request\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/selections/new\"", html, StringComparison.Ordinal);
        Assert.Contains("Start a new data request", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetOrders_WhenAnonymous_IsChallengedBeforeTheReadServiceIsCalled()
    {
        factory.ResetCheckoutServices();
        using var client = CreateNoRedirectClient();

        var response = await client.GetAsync("/orders");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/account/login", response.Headers.Location?.AbsolutePath, ignoreCase: true);
        Assert.Empty(factory.OrderReadService.ListRequests);
    }

    [Fact]
    public async Task GetOrders_WhenPlatformOperatorIsAuthenticated_IsDeniedBeforeTheReadServiceIsCalled()
    {
        factory.ResetCheckoutServices();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "operator-a", "/orders");

        var response = await client.GetAsync("/orders");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/account/access-denied", response.Headers.Location?.AbsolutePath, ignoreCase: true);
        Assert.Empty(factory.OrderReadService.ListRequests);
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

    private static VisiblePurchaseOrderSummary CreateSummary(
        Guid orderId,
        InvestigationState state,
        string collection) => new(
        orderId,
        collection,
        "fixture",
        state,
        new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero));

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
