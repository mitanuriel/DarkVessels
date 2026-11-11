using System.Net;
using System.Text.RegularExpressions;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;
using DarkVessels.Web.IntegrationTests.Checkout;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Results;

public sealed class ResultDetailsTests(CheckoutWebFactory factory) : IClassFixture<CheckoutWebFactory>
{
    private static readonly Guid OrderId = Guid.Parse("a4e9b67c-20c0-40c1-a2cc-6af777a45acd");
    private static readonly Guid SelectionId = Guid.Parse("80a5e635-c25c-4ba5-9eb2-6db9f1e0f2a5");

    [Fact]
    public async Task GetResult_WhenVisibleSucceededOrderExists_RendersSafeProvenanceTimingAndFixturePreview()
    {
        factory.ResetCheckoutServices();
        factory.OrderReadService.Result = CreateSucceededOrder();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", ResultPath());

        var response = await client.GetAsync(ResultPath());
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["order-read", "read"], factory.CallSequence);
        Assert.Contains("id=\"result-fulfilment-status\">Succeeded", html, StringComparison.Ordinal);
        Assert.Contains("id=\"result-source-mode\">fixture", html, StringComparison.Ordinal);
        Assert.Contains("id=\"result-collection\">sentinel-2", html, StringComparison.Ordinal);
        Assert.Contains("fixture-s2-dk-001", html, StringComparison.Ordinal);
        Assert.Contains("2024-09-19 10:15 UTC", html, StringComparison.Ordinal);
        Assert.Contains("2024-09-09", html, StringComparison.Ordinal);
        Assert.Contains("2024-10-09", html, StringComparison.Ordinal);
        Assert.Contains("West 10.0000, south 56.0000, east 10.0100, north 56.0100", html, StringComparison.Ordinal);
        Assert.Contains("id=\"result-elapsed-time\">3 seconds", html, StringComparison.Ordinal);
        Assert.Contains("Simulated fixture processing; no vessel-detection model was run.", html, StringComparison.Ordinal);
        Assert.Contains("id=\"result-preview\"", html, StringComparison.Ordinal);
        Assert.Contains($"src=\"{PreviewPath()}\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture://", html, StringComparison.Ordinal);
        Assert.DoesNotContain("markers-fixture-s1-success", html, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture-result-review", html, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", html, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetResult_WhenOrderIsQueued_ReturnsSafeNotFoundWithoutReadingTheSelection()
    {
        factory.ResetCheckoutServices();
        factory.OrderReadService.Result = CreateQueuedOrder();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", ResultPath());

        var response = await client.GetAsync(ResultPath());
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(["order-read"], factory.CallSequence);
        Assert.DoesNotContain("fixture-s2-dk-001", html, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture://", html, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetResultOrPreview_WhenVisibleOrderFailed_ReturnsSafeNotFoundWithoutReadingTheSelection()
    {
        factory.ResetCheckoutServices();
        factory.OrderReadService.Result = CreateFailedOrder();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", ResultPath());

        var resultResponse = await client.GetAsync(ResultPath());
        var previewResponse = await client.GetAsync(PreviewPath());
        var resultHtml = await resultResponse.Content.ReadAsStringAsync();
        var previewBody = await previewResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, resultResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, previewResponse.StatusCode);
        Assert.Equal(["order-read", "order-read"], factory.CallSequence);
        Assert.DoesNotContain("source_request_timed_out", resultHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("timeout", resultHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture://", resultHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("result-preview", resultHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("source_request_timed_out", previewBody, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture://", previewBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetPreview_WhenVisibleSucceededOrderExists_ReturnsFixtureAssetThroughProtectedRoute()
    {
        factory.ResetCheckoutServices();
        factory.OrderReadService.Result = CreateSucceededOrder();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", PreviewPath());

        var response = await client.GetAsync(PreviewPath());
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/svg+xml", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(["order-read"], factory.CallSequence);
        Assert.Contains("Simulated data — not a vessel-detection result", body, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture://", body, StringComparison.Ordinal);
        Assert.DoesNotContain("markers-fixture-s1-success", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetResultOrPreview_WhenPlatformOperatorSignsIn_IsDeniedBeforeAnyCustomerRead()
    {
        factory.ResetCheckoutServices();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "operator-a", ResultPath());

        var resultResponse = await client.GetAsync(ResultPath());
        var previewResponse = await client.GetAsync(PreviewPath());

        Assert.Equal(HttpStatusCode.Redirect, resultResponse.StatusCode);
        Assert.Equal("/account/access-denied", resultResponse.Headers.Location?.AbsolutePath, ignoreCase: true);
        Assert.Equal(HttpStatusCode.Redirect, previewResponse.StatusCode);
        Assert.Equal("/account/access-denied", previewResponse.Headers.Location?.AbsolutePath, ignoreCase: true);
        Assert.Empty(factory.CallSequence);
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

    private static PurchaseOrder CreateQueuedOrder() => PurchaseOrder.Create(
        id: OrderId,
        confirmation: new CheckoutConfirmation(
            ConfirmationId: Guid.Parse("75435950-fbfa-45ff-899b-e71a1f7568d1"),
            SelectionId: SelectionId,
            SelectedOfferId: "offer-fixture-s2-001"),
        ownerUserId: "buyer-a",
        organisationId: "org-alpha",
        selectedOffer: CreateSelectedOffer(),
        investigationId: Guid.Parse("a032a2a3-14c6-4f78-bf70-b5c46d6bb23e"));

    private static PurchaseOrder CreateSucceededOrder()
    {
        var order = CreateQueuedOrder();
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 11, 15, 0, 0, TimeSpan.Zero);
        order.Investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        order.Investigation.StartProcessing();
        order.Investigation.CompleteSucceeded(
            new FixedTimeProvider(acquiringAtUtc.AddSeconds(3)),
            InvestigationResult.Create(
                resultId: "fixture-result-review",
                sourceMode: "fixture",
                sourceIdentifier: "fixture-s2-dk-001",
                acquiredAtUtc: new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero),
                previewReference: "fixture://v1/previews/fixture-s1-demo.svg",
                processingSummary: "Simulated fixture processing; no vessel-detection model was run.",
                markerSetId: "markers-fixture-s1-success"));
        return order;
    }

    private static PurchaseOrder CreateFailedOrder()
    {
        var order = CreateQueuedOrder();
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 11, 17, 15, 0, TimeSpan.Zero);
        order.Investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        order.Investigation.MarkFailed(
            new FixedTimeProvider(acquiringAtUtc.AddSeconds(3)),
            failureCategory: "timeout",
            safeMessageCode: "source_request_timed_out");
        return order;
    }

    private static SelectedOfferSnapshot CreateSelectedOffer() => new(
        SourceMode: "fixture",
        OfferId: "offer-fixture-s2-001",
        Collection: "sentinel-2",
        AcquiredAtUtc: new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero),
        SourceIdentifier: "fixture-s2-dk-001",
        SpatialContext: new OfferSpatialContext(10.02, 56, 10.03, 56.01),
        SimulatedQuote: new SimulatedQuote(
            Currency: "DKK",
            Amount: 1100m,
            Label: "Simulated quote — no payment is taken"),
        FixtureOutcomeId: "outcome-success-s1");

    private static string ResultPath() => $"/results/{OrderId:D}";

    private static string PreviewPath() => $"{ResultPath()}/preview";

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
