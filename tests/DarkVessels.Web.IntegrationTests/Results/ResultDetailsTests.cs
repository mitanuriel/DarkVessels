using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;
using DarkVessels.Web.IntegrationTests.Checkout;
using DarkVessels.Infrastructure.Providers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace DarkVessels.Web.IntegrationTests.Results;

public sealed class ResultDetailsTests(CheckoutWebFactory factory) : IClassFixture<CheckoutWebFactory>
{
    private static readonly Guid OrderId = Guid.Parse("a4e9b67c-20c0-40c1-a2cc-6af777a45acd");
    private static readonly Guid SelectionId = Guid.Parse("80a5e635-c25c-4ba5-9eb2-6db9f1e0f2a5");

    [Fact]
    public async Task GetResult_WhenVisibleEligibleFixtureOrderExists_RendersSafeProvenancePreviewAndDemoMarkers()
    {
        factory.ResetCheckoutServices();
        factory.OrderReadService.Result = CreateSucceededOrder();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", ResultPath());

        var response = await client.GetAsync(ResultPath());
        var html = await response.Content.ReadAsStringAsync();
        using var markerDocument = JsonDocument.Parse(ExtractMarkerJson(html));
        var markers = markerDocument.RootElement;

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
        Assert.Contains("<figure id=\"result-map\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-describedby=\"result-map-description result-map-status\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"result-map-description\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"result-map-status\" aria-live=\"polite\"", html, StringComparison.Ordinal);
        Assert.Contains("data-marker-json=", html, StringComparison.Ordinal);
        Assert.Contains("read-only-leaflet-map.js", html, StringComparison.Ordinal);
        Assert.Contains("marker-demo-001", html, StringComparison.Ordinal);
        Assert.Contains("marker-demo-002", html, StringComparison.Ordinal);
        Assert.Contains("56.004", html, StringComparison.Ordinal);
        Assert.Contains("10.003", html, StringComparison.Ordinal);
        Assert.Contains("56.006", html, StringComparison.Ordinal);
        Assert.Contains("10.007", html, StringComparison.Ordinal);
        Assert.Contains("Simulated demo marker", html, StringComparison.Ordinal);
        Assert.Contains("not vessel detections", html, StringComparison.Ordinal);
        Assert.Equal(2, markers.GetArrayLength());
        Assert.Equal("marker-demo-001", markers[0].GetProperty("id").GetString());
        Assert.Equal(56.004d, markers[0].GetProperty("latitude").GetDouble());
        Assert.Equal(10.003d, markers[0].GetProperty("longitude").GetDouble());
        Assert.Equal("Simulated demo marker", markers[0].GetProperty("label").GetString());
        Assert.Equal("marker-demo-002", markers[1].GetProperty("id").GetString());
        Assert.Equal(56.006d, markers[1].GetProperty("latitude").GetDouble());
        Assert.Equal(10.007d, markers[1].GetProperty("longitude").GetDouble());
        Assert.DoesNotContain("fixture://", html, StringComparison.Ordinal);
        Assert.DoesNotContain("markers-fixture-s1-success", html, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture-result-s1-success", html, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", html, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", html, StringComparison.Ordinal);
        Assert.DoesNotContain("detected vessel", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("dark vessel", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetResult_WhenVisibleLiveOrderExists_RendersSafeLiveContextWithoutFixtureArtifacts()
    {
        factory.ResetCheckoutServices();
        factory.OrderReadService.Result = CreateSucceededLiveOrder();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", ResultPath());

        var response = await client.GetAsync(ResultPath());
        var html = await response.Content.ReadAsStringAsync();
        var previewResponse = await client.GetAsync(PreviewPath());
        var previewBody = await previewResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, previewResponse.StatusCode);
        Assert.Equal(["order-read", "read", "order-read"], factory.CallSequence);
        Assert.Contains("<h1>Live Sentinel-1 preview result</h1>", html, StringComparison.Ordinal);
        Assert.Contains("id=\"result-source-mode\">live", html, StringComparison.Ordinal);
        Assert.Contains("S1A_IW_GRDH_1SDV_20240919T101500_20240919T101525_055555_06ABCDE_1234", html, StringComparison.Ordinal);
        Assert.Contains(InvestigationResult.SafeLiveProcessingSummary, html, StringComparison.Ordinal);
        Assert.Contains("id=\"result-preview-unavailable\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"result-live-analysis-notice\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"result-simulation-notice\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"result-simulated-summary\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"result-preview\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"result-map\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("marker-demo-001", html, StringComparison.Ordinal);
        Assert.DoesNotContain("preview://", html, StringComparison.Ordinal);
        Assert.DoesNotContain("cdse-preview-", html, StringComparison.Ordinal);
        Assert.DoesNotContain("preview://", previewBody, StringComparison.Ordinal);
        Assert.DoesNotContain("cdse-preview-", previewBody, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("fixture", "fixture-result-not-known", "markers-fixture-s1-success")]
    [InlineData("fixture", "fixture-result-s1-success", "markers-not-known")]
    public async Task GetResult_WhenSucceededOrderDoesNotMatchTrustedFixtureMarkers_RendersNoMarkerMap(
        string sourceMode,
        string resultId,
        string markerSetId)
    {
        factory.ResetCheckoutServices();
        factory.OrderReadService.Result = CreateSucceededOrder(sourceMode, resultId, markerSetId);
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a", ResultPath());

        var response = await client.GetAsync(ResultPath());
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["order-read", "read"], factory.CallSequence);
        Assert.Contains("id=\"result-map-unavailable\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"result-map\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("marker-demo-001", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Simulated demo marker", html, StringComparison.Ordinal);
        Assert.DoesNotContain("markers-fixture-s1-success", html, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture-result-s1-success", html, StringComparison.Ordinal);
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

    [Fact]
    public async Task GetResultMapScript_ValidatesSafeMarkersAndNeverWritesLabelsAsHtml()
    {
        using var client = CreateNoRedirectClient();

        var response = await client.GetAsync("/js/result-map.js");
        var sharedMapResponse = await client.GetAsync("/js/read-only-leaflet-map.js");
        var script = await response.Content.ReadAsStringAsync();
        var sharedMapScript = await sharedMapResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, sharedMapResponse.StatusCode);
        Assert.Contains("simulatedDemoLabel", script, StringComparison.Ordinal);
        Assert.Contains("Number.isFinite", script, StringComparison.Ordinal);
        Assert.Matches("marker\\.longitude\\s*>=\\s*-180", script);
        Assert.Matches("marker\\.longitude\\s*<=\\s*180", script);
        Assert.Matches("marker\\.latitude\\s*>=\\s*-90", script);
        Assert.Matches("marker\\.latitude\\s*<=\\s*90", script);
        Assert.Contains("new Set(", script, StringComparison.Ordinal);
        Assert.Contains("popupContent.textContent = marker.label", script, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", script, StringComparison.Ordinal);
        Assert.Contains("createReadOnlyMap", sharedMapScript, StringComparison.Ordinal);
        Assert.Contains("keyboard: false", sharedMapScript, StringComparison.Ordinal);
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

    private static PurchaseOrder CreateSucceededOrder(
        string sourceMode = "fixture",
        string resultId = "fixture-result-s1-success",
        string markerSetId = "markers-fixture-s1-success")
    {
        var order = CreateQueuedOrder();
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 11, 15, 0, 0, TimeSpan.Zero);
        order.Investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        order.Investigation.StartProcessing(new FixedTimeProvider(acquiringAtUtc.AddSeconds(1)));
        order.Investigation.CompleteSucceeded(
            new FixedTimeProvider(acquiringAtUtc.AddSeconds(3)),
            InvestigationResult.Create(
                resultId,
                sourceMode,
                sourceIdentifier: "fixture-s2-dk-001",
                acquiredAtUtc: new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero),
                previewReference: "fixture://v1/previews/fixture-s1-demo.svg",
                processingSummary: "Simulated fixture processing; no vessel-detection model was run.",
                markerSetId));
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

    [Fact]
    public async Task Order_ExplainsMissingLiveFileAndNeverSubstitutesDemoImagery()
    {
        factory.ResetCheckoutServices();
        factory.OrderReadService.Result = CreateSucceededLiveOrder();
        using var client = CreateNoRedirectClient();
        var path = $"/orders/{OrderId:D}";
        await SignInAsync(client, "buyer-a", path);
        var html = await client.GetStringAsync(path);
        Assert.Contains("preview is unavailable", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Download PNG", html, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(PreviewPath() + "?download=true")).StatusCode);
    }

    [Fact]
    public async Task LivePreview_ReopensSamePrivatePngAndDownloadsOnlyOnRequest()
    {
        factory.ResetCheckoutServices();
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var store = new FileSystemProviderPreviewStore(directory.FullName);
            using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(
                services => services.AddSingleton<IProviderPreviewStore>(store)));
            using var client = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            await SignInAsync(client, "buyer-a", ResultPath());
            factory.OrderReadService.Result = CreateQueuedOrder(CreateLiveSelectedOffer());
            var queued = await client.GetStringAsync($"/orders/{OrderId:D}");
            Assert.Contains("scene-viewer.js", queued);
            Assert.Contains("order-progress.js", queued);
            Assert.DoesNotContain("id=\"scene-frame\"", queued);
            factory.OrderReadService.Result = CreateSucceededLiveOrder();
            var png = TestRadarPreview.Bytes;
            await File.WriteAllBytesAsync(Path.Combine(directory.FullName, new string('b', 64) + ".png"), png);
            var expected = await store.ReadAsync($"preview://v1/{new string('b', 64)}.png", 2097152);
            Assert.NotNull(expected);
            var html = await client.GetStringAsync($"/orders/{OrderId:D}");
            foreach (var page in new[] { html, await client.GetStringAsync(ResultPath()) })
            {
                Assert.Contains("Sentinel-1 GRD", page);
                Assert.Contains("56.0050° N, 10.0050° E", page);
                Assert.Contains("2024-09-19 10:15:00 UTC", page);
                Assert.Contains("Zoom in", page);
                Assert.Contains("Zoom out", page);
                Assert.Contains("Recenter", page);
                Assert.Contains("Reset view", page);
                Assert.Contains("Drag", page);
                Assert.Contains("Contains modified Copernicus Sentinel data", page);
                Assert.Contains("scene-viewer.js", page);
            }
            Assert.Contains("View full preview", html);
            Assert.Contains("Download PNG", html);
            Assert.DoesNotContain("preview://", html);
            foreach (var download in new[] { false, true, true })
            {
                using var response = await client.GetAsync(PreviewPath() + (download ? "?download=true" : ""));
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                Assert.True(response.Headers.CacheControl?.NoStore);
                Assert.Equal(download ? "attachment" : null, response.Content.Headers.ContentDisposition?.DispositionType);
                Assert.Equal(expected.Content, await response.Content.ReadAsByteArrayAsync());
            }

            factory.OrderReadService.Result = null;
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(PreviewPath() + "?download=true")).StatusCode);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static PurchaseOrder CreateSucceededLiveOrder()
    {
        var order = CreateQueuedOrder(CreateLiveSelectedOffer());
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 11, 15, 0, 0, TimeSpan.Zero);
        order.Investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        order.Investigation.StartProcessing(new FixedTimeProvider(acquiringAtUtc.AddSeconds(1)));
        order.Investigation.CompleteSucceeded(
            new FixedTimeProvider(acquiringAtUtc.AddSeconds(3)),
            InvestigationResult.CreateLive(
                resultId: $"cdse-preview-{new string('a', 64)}",
                sourceIdentifier: "S1A_IW_GRDH_1SDV_20240919T101500_20240919T101525_055555_06ABCDE_1234",
                acquiredAtUtc: new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero),
                previewReference: $"preview://v1/{new string('b', 64)}.png"));
        return order;
    }

    private static PurchaseOrder CreateQueuedOrder(SelectedOfferSnapshot? selectedOffer = null)
    {
        var offer = selectedOffer ?? CreateSelectedOffer();

        return PurchaseOrder.Create(
            id: OrderId,
            confirmation: new CheckoutConfirmation(
                ConfirmationId: Guid.Parse("75435950-fbfa-45ff-899b-e71a1f7568d1"),
                SelectionId: SelectionId,
                SelectedOfferId: offer.OfferId),
            ownerUserId: "buyer-a",
            organisationId: "org-alpha",
            selectedOffer: offer,
            investigationId: Guid.Parse("a032a2a3-14c6-4f78-bf70-b5c46d6bb23e"),
            correlationId: Guid.Parse("8c7dfc91-5af9-466c-89ef-34b3a680b205"),
            timeProvider: new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 14, 59, 0, TimeSpan.Zero)));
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

    private static SelectedOfferSnapshot CreateLiveSelectedOffer() => new(
        SourceMode: "live",
        OfferId: "offer-live-s1-001",
        Collection: "sentinel-1",
        AcquiredAtUtc: new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero),
        SourceIdentifier: "S1A_IW_GRDH_1SDV_20240919T101500_20240919T101525_055555_06ABCDE_1234",
        SpatialContext: new OfferSpatialContext(10.02, 56, 10.03, 56.01),
        SimulatedQuote: new SimulatedQuote(
            Currency: "DKK",
            Amount: 1100m,
            Label: "Simulated quote — no payment is taken"),
        FixtureOutcomeId: null);

    private static string ResultPath() => $"/results/{OrderId:D}";

    private static string PreviewPath() => $"{ResultPath()}/preview";

    private static string ExtractMarkerJson(string html)
    {
        var match = Regex.Match(
            html,
            "data-marker-json=\"(?<markers>[^\"]+)\"",
            RegexOptions.CultureInvariant);

        Assert.True(match.Success, "Expected the result map to receive safe marker data.");
        return WebUtility.HtmlDecode(match.Groups["markers"].Value);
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

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
