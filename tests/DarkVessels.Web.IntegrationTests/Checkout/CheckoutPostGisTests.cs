using System.Net;
using System.Text.RegularExpressions;
using DarkVessels.Domain.Investigations;
using DarkVessels.Web.IntegrationTests.Selections;
using DarkVessels.Domain.Offers;
using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Providers;
using DarkVessels.Infrastructure.Workers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NetTopologySuite.Geometries;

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
    public async Task PostCheckout_WhenFixtureOfferIsVisible_PersistsOneOrderAndQueuedInvestigationThenRedirectsToConfirmedOrder()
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
        Assert.Equal($"/orders/{order.Id:D}", firstConfirmation.Headers.Location?.OriginalString);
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

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public Task LiveAarhus_OrderPersistsOnceAndProvidesTheWorkerPngWithoutReacquisition() =>
        VerifyOrderAsync("sentinel-1");

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public Task OpticalOrder_RetainsCloudAndTrueColourContextAcrossProtectedReads() =>
        VerifyOrderAsync("sentinel-2");

    private async Task VerifyOrderAsync(string collection)
    {
        var optical = collection == "sentinel-2";
        await factory.ResetCheckoutSelectionsAsync();
        var options = DataSelectionDbContextOptions.CreateForPostgres(WebPostGisTestProfile.GetRequiredConnectionString());
        var id = PostGisCheckoutWebFactory.CheckoutSelectionId;
        await using (var database = new DataSelectionDbContext(options))
        {
            var selection = await database.DataSelections.SingleAsync(row => row.Id == id);
            selection.SourceMode = "live";
            selection.RequestedCollections = [collection];
            selection.AreaOfInterest = new GeometryFactory(new PrecisionModel(), 4326).CreatePolygon(
            [
                new Coordinate(10.194777414112, 56.12554716659),
                new Coordinate(10.275222585887999, 56.12554716659),
                new Coordinate(10.275222585887999, 56.17045283341),
                new Coordinate(10.194777414112, 56.17045283341),
                new Coordinate(10.194777414112, 56.12554716659)
            ]);
            await database.SaveChangesAsync();
        }

        var root = Directory.CreateTempSubdirectory();
        try
        {
            var store = new FileSystemProviderPreviewStore(root.FullName);
            var provider = new ControlledProvider(store, collection);
            using var live = new LiveHost(root.FullName);
            using var host = live.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IProviderPreviewStore>(store);
                services.AddSingleton<IInvestigationDataProvider>(provider);
            }));
            using var client = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            var path = CheckoutPath(id, "controlled-scene");
            await SignInAsync(client, "buyer-a", path, live.FixturePassword);
            var html = await client.GetStringAsync(path);
            Assert.Contains(optical ? "Sentinel-2" : "Copernicus Sentinel-1", html);
            var envelope = ExtractHiddenInput(html, "ConfirmationEnvelope");
            var token = ExtractHiddenInput(html, "__RequestVerificationToken");
            var first = await PostConfirmationAsync(client, path, envelope, token);
            var repeated = await PostConfirmationAsync(client, path, envelope, token);
            var order = Assert.Single(await factory.GetPurchaseOrdersAsync());
            Assert.Equal($"/orders/{order.Id:D}", first.Headers.Location?.OriginalString);
            Assert.Equal(first.Headers.Location, repeated.Headers.Location);
            Assert.Null(order.SelectedOffer.FixtureOutcomeId);
            Assert.Equal(InvestigationState.Queued, order.Investigation.State);
            var processor = new ProviderTerminalOutcomeProcessor(provider,
                new SafeOperationalDiagnosticRecorder(FixtureSafeMessageCatalog.LoadEmbedded(),
                    NullLogger<SafeOperationalDiagnosticRecorder>.Instance),
                TimeProvider.System, host.Services.GetRequiredService<ProviderRequestBounds>(),
                collections: host.Services.GetRequiredService<LiveCollections>());
            var worker = new ConfirmedLiveOrderWorkerTransaction(options, processor, TimeProvider.System,
                store, NullLogger<ConfirmedLiveOrderWorkerTransaction>.Instance);
            Assert.True(await worker.ProcessOneAsync());
            Assert.False(await worker.ProcessOneAsync());
            var page = await client.GetStringAsync(first.Headers.Location);
            Assert.Contains("Download PNG", page);
            Assert.Contains("10.1948", page);
            Assert.Contains("17:09:53 UTC", page);
            var review = await client.GetStringAsync($"/results/{order.Id:D}");
            Assert.Contains("View full preview", review);
            if (optical)
            {
                foreach (var content in new[] { html, page, review })
                {
                    Assert.Contains("True colour", content);
                    Assert.Contains("12.5%", content);
                    Assert.DoesNotContain("backscatter", content);
                    Assert.DoesNotContain("Sentinel-1", content);
                }
            }
            Assert.DoesNotContain("marker-demo-", review);
            Assert.Contains("selection-review-map", review);
            Assert.DoesNotContain("order-progress.js", page);
            var url = $"/results/{order.Id:D}/preview";
            using var download = await client.GetAsync(url + "?download=true");
            Assert.Equal(optical ? "sentinel-2-true-colour.png" : "sentinel-1-preview.png",
                download.Content.Headers.ContentDisposition?.FileName);
            var completed = Assert.Single(await factory.GetPurchaseOrdersAsync());
            var stored = await store.ReadAsync(completed.Investigation.Result!.PreviewReference, 2097152);
            Assert.NotNull(stored);
            Assert.Equal(stored.Content, await client.GetByteArrayAsync(url));
            Assert.Equal(stored.Content, await client.GetByteArrayAsync(url + "?download=true"));
            foreach (var user in new[] { null, "buyer-b", "buyer-c", "analyst-a", "operator-a" })
            {
                using var other = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
                if (user is not null)
                {
                    await SignInAsync(other, user, "/orders", live.FixturePassword);
                }

                foreach (var route in new[] { $"/orders/{order.Id:D}", $"/results/{order.Id:D}", url, url + "?download=true" })
                {
                    using var response = await other.GetAsync(route);
                    if (user == "analyst-a")
                    {
                        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                    }
                    else
                    {
                        Assert.True(response.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Forbidden or HttpStatusCode.NotFound);
                        Assert.DoesNotContain(optical ? "S2B_MSIL2A_TEST" : "S1_TEST", await response.Content.ReadAsStringAsync());
                    }
                }
            }

            Assert.Equal(1, provider.Acquisitions);
            Assert.Equal(2, provider.Searches);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private sealed class LiveHost(string root) : PostGisSelectionWebFactory
    {
        protected override IReadOnlyCollection<KeyValuePair<string, string?>> AdditionalConfiguration =>
        [
            new("SourcePolicy:Mode", "Live"),
            new("SourcePolicy:Sentinel2Enabled", "true"),
            new("SourcePolicy:LiveEnabled", "true"),
            new("DemoRegistration:Enabled", "false"),
            new("Copernicus:PreviewRoot", root),
            new("Copernicus:ClientId", "test-client"),
            new("Copernicus:ClientSecret", "test-secret")
        ];
    }

    private sealed class ControlledProvider(IProviderPreviewStore store, string collection) : IInvestigationDataProvider
    {
        public int Searches { get; private set; }
        public int Acquisitions { get; private set; }

        public Task<ProviderOfferSearchOutcome> FindOffersAsync(ProviderOfferSearchRequest request, CancellationToken cancellationToken)
        {
            Searches++;
            Assert.Equal(collection, request.Collection);
            Assert.Equal(new DateOnly(2024, 9, 9), request.DateRange.Start);
            Assert.Equal(new DateOnly(2024, 10, 9), request.DateRange.End);
            Assert.Equal(10.194777414112, request.AreaOfInterest.Positions[0].Longitude);
            return Task.FromResult<ProviderOfferSearchOutcome>(new ProviderOffersFound(
                [new ProviderOffer("controlled-scene", collection, collection == "sentinel-2" ? "S2B_MSIL2A_TEST" : "S1_TEST",
                    new DateTimeOffset(2024, 10, 8, 17, 9, 53, TimeSpan.Zero), new OfferSpatialContext(10, 56, 11, 57),
                    collection == "sentinel-2" ? 12.5 : null)]));
        }

        public async Task<ProviderAcquisitionOutcome> AcquireAsync(ProviderAcquisitionRequest request, CancellationToken cancellationToken)
        {
            Acquisitions++;
            Assert.Equal("controlled-scene", request.Offer.OfferId);
            Assert.Equal(10.194777414112, request.AreaOfInterest.Positions[0].Longitude);
            using var stream = new MemoryStream(TestRadarPreview.Bytes);
            var stored = await store.StoreAsync(stream, new ProviderPreviewStorageRequest("image/png", 256, 256, 2097152), cancellationToken);
            Assert.NotNull(stored);
            return new ProviderAcquisitionSucceeded("cdse-preview-" + new string('a', 64),
                request.Offer.SourceIdentifier, request.Offer.AcquiredAtUtc, stored.PreviewReference,
                stored.ContentType, stored.ByteCount, ProviderAcquisitionSucceeded.SummaryFor(collection));
        }
    }

    private HttpClient CreateNoRedirectClient() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false
    });

    private async Task SignInAsync(HttpClient client, string userId, string returnUrl, string? password = null)
    {
        var loginPage = await client.GetAsync($"/account/login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        var antiForgeryToken = ExtractHiddenInput(await loginPage.Content.ReadAsStringAsync(), "__RequestVerificationToken");

        var response = await client.PostAsync(
            $"/account/login?returnUrl={Uri.EscapeDataString(returnUrl)}",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.UserId"] = userId,
                ["Input.Password"] = password ?? factory.FixturePassword,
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
