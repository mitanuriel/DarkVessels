using System.Net;
using System.Text.RegularExpressions;
using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;
using DarkVessels.Infrastructure.Reviews;
using DarkVessels.Web.IntegrationTests.Checkout;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Orders;

public sealed class OperationalReviewTests(CheckoutWebFactory factory) : IClassFixture<CheckoutWebFactory>
{
    private static readonly Guid OrderId = Guid.Parse("f4079efa-6328-4b9b-bd3f-95597733d510");
    private static readonly Guid SelectionId = Guid.Parse("2eafab32-2b2c-4f75-9a7a-871d81ab3577");

    [Fact]
    public async Task GetOperationalReview_WhenAnalystViewsCompletedOrganisationOrder_RendersPreviewProvenanceTimelineAndSafeScope()
    {
        factory.ResetCheckoutServices();
        factory.OrderReadService.Result = CreateSucceededOrder();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "analyst-a", ReviewPath());

        var response = await client.GetAsync(ReviewPath());
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["order-read"], factory.CallSequence);
        Assert.Contains("id=\"operational-review-fulfilment-status\">Succeeded", html, StringComparison.Ordinal);
        Assert.Contains("id=\"operational-review-source-mode\">fixture", html, StringComparison.Ordinal);
        Assert.Contains("fixture-s2-dk-001", html, StringComparison.Ordinal);
        Assert.Contains("2024-09-19 10:15 UTC", html, StringComparison.Ordinal);
        Assert.Contains("id=\"operational-review-timeline\"", html, StringComparison.Ordinal);
        Assert.Contains("Queued — 2026-11-17 11:00 UTC", html, StringComparison.Ordinal);
        Assert.Contains("Succeeded — 2026-11-17 11:03 UTC", html, StringComparison.Ordinal);
        Assert.Contains("id=\"operational-review-preview\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"operational-review-form\"", html, StringComparison.Ordinal);
        Assert.Contains("Usable", html, StringComparison.Ordinal);
        Assert.Contains("Requires follow-up", html, StringComparison.Ordinal);
        Assert.Contains("operational usability check", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("not a scientific detection conclusion", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("fixture://", html, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", html, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", html, StringComparison.Ordinal);
        Assert.DoesNotContain("dark vessel", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PostOperationalReview_WhenAnalystSubmitsDefinedOutcome_UsesTrustedIdentityAndRedirects()
    {
        factory.ResetCheckoutServices();
        factory.OrderReadService.Result = CreateSucceededOrder();
        factory.OperationalReviewService.Result = OperationalReviewRecordingResult.Recorded;
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "analyst-a", ReviewPath());
        var antiForgeryToken = ExtractHiddenInput(
            await (await client.GetAsync(ReviewPath())).Content.ReadAsStringAsync(),
            "__RequestVerificationToken");

        var response = await client.PostAsync(
            ReviewPath(),
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Status"] = nameof(OperationalReviewStatus.RequiresFollowUp),
                ["__RequestVerificationToken"] = antiForgeryToken
            }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(ReviewPath(), response.Headers.Location?.OriginalString);
        Assert.Equal(["order-read", "operational-review-record"], factory.CallSequence);
        var review = Assert.Single(factory.OperationalReviewService.Requests);
        Assert.Equal(OrderId, review.OrderId);
        Assert.Equal(
            new RequestingUser("analyst-a", "org-alpha", PlatformRole.MaritimeAnalyst),
            review.Requester);
        Assert.Equal(OperationalReviewStatus.RequiresFollowUp, review.Status);
    }

    [Fact]
    public async Task PostOperationalReview_WhenOutcomeIsMissing_RerendersWithoutRecording()
    {
        factory.ResetCheckoutServices();
        factory.OrderReadService.Result = CreateSucceededOrder();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "analyst-a", ReviewPath());
        var antiForgeryToken = ExtractHiddenInput(
            await (await client.GetAsync(ReviewPath())).Content.ReadAsStringAsync(),
            "__RequestVerificationToken");

        var response = await client.PostAsync(
            ReviewPath(),
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = antiForgeryToken
            }));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["order-read", "order-read"], factory.CallSequence);
        Assert.Empty(factory.OperationalReviewService.Requests);
        Assert.Contains("Choose whether the delivery is usable or requires follow-up.", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetOperationalReview_WhenBuyerOrOperatorRequestsIt_IsDeniedBeforeAnyCustomerRead()
    {
        factory.ResetCheckoutServices();
        using var buyerClient = CreateNoRedirectClient();
        await SignInAsync(buyerClient, "buyer-a", ReviewPath());

        var buyerResponse = await buyerClient.GetAsync(ReviewPath());

        using var operatorClient = CreateNoRedirectClient();
        await SignInAsync(operatorClient, "operator-a", ReviewPath());
        var operatorResponse = await operatorClient.GetAsync(ReviewPath());

        Assert.Equal(HttpStatusCode.Redirect, buyerResponse.StatusCode);
        Assert.Equal("/account/access-denied", buyerResponse.Headers.Location?.AbsolutePath, ignoreCase: true);
        Assert.Equal(HttpStatusCode.Redirect, operatorResponse.StatusCode);
        Assert.Equal("/account/access-denied", operatorResponse.Headers.Location?.AbsolutePath, ignoreCase: true);
        Assert.Empty(factory.CallSequence);
    }

    [Fact]
    public async Task GetOperationalReview_WhenAlreadyRecorded_ShowsTheSeparateImmutableOutcomeWithoutReviewerIdentity()
    {
        factory.ResetCheckoutServices();
        var order = CreateSucceededOrder();
        order.RecordOperationalReview(OperationalReview.Record(
            "analyst-a",
            new DateTimeOffset(2026, 11, 17, 12, 0, 0, TimeSpan.Zero),
            OperationalReviewStatus.Usable));
        factory.OrderReadService.Result = order;
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "analyst-a", ReviewPath());

        var response = await client.GetAsync(ReviewPath());
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("id=\"operational-review-status\">Usable", html, StringComparison.Ordinal);
        Assert.Contains("id=\"operational-review-recorded-at\">2026-11-17 12:00 UTC", html, StringComparison.Ordinal);
        Assert.Contains("does not alter the acquisition result", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("id=\"operational-review-form\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("analyst-a", html, StringComparison.Ordinal);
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

    private static PurchaseOrder CreateSucceededOrder()
    {
        var order = PurchaseOrder.Create(
            id: OrderId,
            confirmation: new CheckoutConfirmation(
                ConfirmationId: Guid.Parse("ed6d7b6a-639e-4c14-a270-cd689b3f44ab"),
                SelectionId: SelectionId,
                SelectedOfferId: "offer-fixture-s2-001"),
            ownerUserId: "buyer-a",
            organisationId: "org-alpha",
            selectedOffer: new SelectedOfferSnapshot(
                SourceMode: "fixture",
                OfferId: "offer-fixture-s2-001",
                Collection: "sentinel-2",
                AcquiredAtUtc: new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero),
                SourceIdentifier: "fixture-s2-dk-001",
                SpatialContext: new OfferSpatialContext(10.02, 56, 10.03, 56.01),
                SimulatedQuote: new SimulatedQuote(
                    Currency: "DKK",
                    Amount: 1250m,
                    Label: "Simulated quote — no payment is taken"),
                FixtureOutcomeId: "outcome-success-s1"),
            investigationId: Guid.Parse("12d17ff5-0d17-4f97-8f9f-60e032aa16eb"),
            correlationId: Guid.Parse("38aa96e6-2914-4b7a-bc4a-aa7f42f90d0d"),
            timeProvider: new FixedTimeProvider(new DateTimeOffset(2026, 11, 17, 11, 0, 0, TimeSpan.Zero)));
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 17, 11, 0, 0, TimeSpan.Zero);
        order.Investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        order.Investigation.StartProcessing(new FixedTimeProvider(acquiringAtUtc.AddMinutes(1)));
        order.Investigation.CompleteSucceeded(
            new FixedTimeProvider(acquiringAtUtc.AddMinutes(3)),
            InvestigationResult.Create(
                resultId: "fixture-result-s1-success",
                sourceMode: "fixture",
                sourceIdentifier: "fixture-s2-dk-001",
                acquiredAtUtc: new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero),
                previewReference: "fixture://v1/previews/fixture-s1-demo.svg",
                processingSummary: "Simulated fixture processing; no vessel-detection model was run.",
                markerSetId: "markers-fixture-s1-success"));
        return order;
    }

    private static string ReviewPath() => $"/orders/{OrderId:D}/operational-review";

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
