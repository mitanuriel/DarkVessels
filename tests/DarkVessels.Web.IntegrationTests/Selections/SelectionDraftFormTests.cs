using System.Net;
using System.Text.RegularExpressions;
using DarkVessels.Domain.Access;
using DarkVessels.Infrastructure.Selections;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Selections;

public sealed class SelectionDraftFormTests(SelectionCreationWebFactory factory)
    : IClassFixture<SelectionCreationWebFactory>
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public async Task LiveForm_RequiresOneEnabledCollectionBeforeCreatingSelection(bool enabled, bool both)
    {
        using var host = new LiveSelectionFactory(enabled);
        host.CreationService.Reset(SelectionCreationResult.Created(Guid.NewGuid()));
        using var client = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignInAsync(client, "buyer-a", host.FixturePassword);
        var html = await client.GetStringAsync("/selections/new");
        Assert.Contains("type=\"radio\"", html);
        Assert.Equal(enabled, html.Contains("True colour", StringComparison.Ordinal));
        var fields = new List<KeyValuePair<string, string>>
        {
            new("Input.AoiGeoJson", WebSelectionFixtureLoader.LoadGeometry("selection-valid-s1")),
            new("Input.StartDate", "2024-09-09"),
            new("Input.EndDate", "2024-10-09"),
            new("Input.Collections", "sentinel-2"),
            new("__RequestVerificationToken", await GetAntiForgeryTokenAsync(client))
        };
        if (both) fields.Add(new("Input.Collections", "sentinel-1"));
        var response = await client.PostAsync("/selections/new?handler=create", new FormUrlEncodedContent(fields));
        if (enabled && !both)
        {
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Single(host.CreationService.Requests);
        }
        else
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Empty(host.CreationService.Requests);
        }
    }

    [Fact]
    public async Task GetNewSelection_WhenBuyerIsAuthenticated_RendersTheFullMapSelectionContract()
    {
        factory.CreationService.Reset();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a");

        var pageResponse = await client.GetAsync("/selections/new");
        var html = await pageResponse.Content.ReadAsStringAsync();
        var scriptResponse = await client.GetAsync("/js/selection-map.js");
        var script = await scriptResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Contains("class=\"app-shell app-shell--selection\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"app-main app-main--selection\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"selection-workspace\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"selection-heading\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"signed-in-user\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"signed-in-organisation\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"signed-in-role\"", html, StringComparison.Ordinal);
        Assert.Contains("<section id=\"selection-map\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"Interactive area-of-interest map\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"selection-basemap-status\"", html, StringComparison.Ordinal);
        Assert.Contains("Map unavailable", html, StringComparison.Ordinal);
        Assert.Contains("aria-describedby=\"selection-map-instructions selection-map-status\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"selection-map-instructions\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"selection-date-timeline\"", html, StringComparison.Ordinal);
        Assert.Contains("Observation window", html, StringComparison.Ordinal);
        Assert.Contains("data-maximum-inclusive-days=\"31\"", html, StringComparison.Ordinal);
        Assert.Contains("Maximum area: 25 km", html, StringComparison.Ordinal);
        Assert.Contains("Maximum 31 days, including both dates.", html, StringComparison.Ordinal);
        Assert.Contains(
            "aria-describedby=\"selection-date-limit selection-start-date-validation\"",
            html,
            StringComparison.Ordinal);
        Assert.Contains("Purchase data", html, StringComparison.Ordinal);
        Assert.Matches("<button[^>]*id=\"selection-request-review-draft\"[^>]*type=\"button\"", html);
        Assert.Matches("<button[^>]*id=\"selection-load-demo-request\"[^>]*type=\"button\"[^>]*hidden", html);
        Assert.Contains("Load a demo request", html, StringComparison.Ordinal);
        Assert.Contains("id=\"selection-area-actions\"", html, StringComparison.Ordinal);
        Assert.Matches("<details[^>]*id=\"selection-area-actions\"[^>]*hidden", html);
        Assert.Contains("<summary>Area actions</summary>", html, StringComparison.Ordinal);
        Assert.Contains("id=\"selection-map-clear-area\"", html, StringComparison.Ordinal);
        Assert.Contains("for=\"selection-tool\">Drawing tool", html, StringComparison.Ordinal);
        Assert.Contains("<option value=\"polygon\">Polygon</option>", html, StringComparison.Ordinal);
        Assert.Contains("<option value=\"rectangle\">Rectangle</option>", html, StringComparison.Ordinal);
        Assert.Matches("<input[^>]*id=\"selection-square\"[^>]*type=\"checkbox\"[^>]*checked", html);
        Assert.Contains("Keep square", html, StringComparison.Ordinal);
        Assert.Matches("<button[^>]*id=\"selection-cancel\"[^>]*type=\"button\"", html);
        Assert.Contains("Remove area", html, StringComparison.Ordinal);
        Assert.Matches("<button[^>]*id=\"selection-map-review-draft\"[^>]*type=\"button\"", html);
        Assert.Matches("<section[^>]*id=\"selection-map-draft-confirmation\"[^>]*hidden", html);
        Assert.Matches("<button[^>]*id=\"selection-map-confirm-draft\"[^>]*type=\"submit\"[^>]*disabled", html);
        Assert.Matches("<button[^>]*id=\"selection-map-edit-draft\"[^>]*type=\"button\"", html);
        Assert.Contains("Change area, dates or collections", html, StringComparison.Ordinal);
        Assert.Contains("id=\"selection-map-alternative\"", html, StringComparison.Ordinal);
        Assert.Contains("<summary>Alternative area input</summary>", html, StringComparison.Ordinal);
        Assert.Contains("GeoJSON area input (keyboard alternative)", html, StringComparison.Ordinal);
        Assert.Contains("Use the map or open this alternative to enter one GeoJSON Polygon geometry.", html, StringComparison.Ordinal);
        Assert.Matches("<button[^>]*id=\"selection-map-alternative-confirm-draft\"[^>]*type=\"submit\"", html);
        Assert.DoesNotContain("id=\"selection-map-clear\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"selection-map-undo\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"selection-request-panel\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"selection-map-review-offers\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("action=\"/checkout\"", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("role=\"dialog\"", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("leaflet@1.9.4", html, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, scriptResponse.StatusCode);
        Assert.Contains("coordinates", script, StringComparison.Ordinal);
        Assert.Contains("demoSelection", script, StringComparison.Ordinal);
        Assert.DoesNotContain("selection-map-fallback", script, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostCreate_WhenBuyerDraftIsInvalid_RendersSafeFieldErrorsWithoutCreatingASelection()
    {
        factory.CreationService.Reset();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a");
        var antiForgeryToken = await GetAntiForgeryTokenAsync(client);

        var response = await client.PostAsync(
            "/selections/new?handler=create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.AoiGeoJson"] = "not-json",
                ["Input.StartDate"] = "2024-10-10",
                ["Input.EndDate"] = "2024-09-09",
                ["Input.Collections"] = "sentinel-3",
                ["__RequestVerificationToken"] = antiForgeryToken
            }));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("The AOI must be valid GeoJSON.", html, StringComparison.Ordinal);
        Assert.Contains("The end date must not precede the start date.", html, StringComparison.Ordinal);
        Assert.Contains("Select a supported collection.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"draft-validation-success\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("/selections/", response.Headers.Location?.OriginalString ?? string.Empty, StringComparison.Ordinal);
        Assert.Empty(factory.CreationService.Requests);
    }

    [Fact]
    public async Task PostCreate_WhenDateRangeExceedsThirtyOneInclusiveDays_ShowsConcreteErrorWithoutCreatingSelection()
    {
        factory.CreationService.Reset();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a");
        var antiForgeryToken = await GetAntiForgeryTokenAsync(client);

        var response = await client.PostAsync(
            "/selections/new?handler=create",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.AoiGeoJson"] = WebSelectionFixtureLoader.LoadGeometry("selection-valid-s1"),
                ["Input.StartDate"] = "2026-09-27",
                ["Input.EndDate"] = "2026-10-28",
                ["Input.Collections"] = "sentinel-1",
                ["__RequestVerificationToken"] = antiForgeryToken
            }));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "Choose a date range of 31 days or fewer, including both dates.",
            html,
            StringComparison.Ordinal);
        Assert.Contains("id=\"Input_EndDate\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-invalid=\"true\"", html, StringComparison.Ordinal);
        Assert.Empty(factory.CreationService.Requests);
    }

    [Fact]
    public async Task PostCreate_WhenBuyerDraftIsValid_CreatesASelectionFromTrustedIdentityAndRedirectsToReview()
    {
        var createdSelectionId = Guid.Parse("7e727775-24cb-49e6-9cf5-7e885c43d3e5");
        factory.CreationService.Reset(SelectionCreationResult.Created(createdSelectionId));
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a");
        var antiForgeryToken = await GetAntiForgeryTokenAsync(client);

        var response = await client.PostAsync(
            "/selections/new?handler=create",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>(
                    "Input.AoiGeoJson",
                    WebSelectionFixtureLoader.LoadGeometry("selection-valid-s1")),
                new KeyValuePair<string, string>("Input.StartDate", "2024-09-09"),
                new KeyValuePair<string, string>("Input.EndDate", "2024-10-09"),
                new KeyValuePair<string, string>("Input.Collections", "sentinel-1"),
                new KeyValuePair<string, string>("Input.Collections", "sentinel-2"),
                new KeyValuePair<string, string>("__RequestVerificationToken", antiForgeryToken)
            ]));
        var capturedRequest = Assert.Single(factory.CreationService.Requests);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal($"/selections/{createdSelectionId}", response.Headers.Location.OriginalString);
        Assert.Equal(new RequestingUser("buyer-a", "org-alpha", PlatformRole.Buyer), capturedRequest.RequestingUser);
        Assert.Equal(new DateOnly(2024, 9, 9), capturedRequest.DateRange.Start);
        Assert.Equal(new DateOnly(2024, 10, 9), capturedRequest.DateRange.End);
        Assert.Equal(["sentinel-1", "sentinel-2"], capturedRequest.Collections.Values);
        Assert.Equal(10d, capturedRequest.AreaOfInterest.Positions[0].Longitude);
        Assert.Equal(56d, capturedRequest.AreaOfInterest.Positions[0].Latitude);
    }

    [Fact]
    public async Task PostCreate_WhenDraftMatchesTheSingleSentinelOneFixture_RedirectsDirectlyToPurchase()
    {
        var createdSelectionId = Guid.Parse("7e727775-24cb-49e6-9cf5-7e885c43d3e5");
        factory.CreationService.Reset(SelectionCreationResult.Created(createdSelectionId));
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a");
        var antiForgeryToken = await GetAntiForgeryTokenAsync(client);

        var response = await client.PostAsync(
            "/selections/new?handler=create",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>(
                    "Input.AoiGeoJson",
                    WebSelectionFixtureLoader.LoadGeometry("selection-valid-s1")),
                new KeyValuePair<string, string>("Input.StartDate", "2024-09-09"),
                new KeyValuePair<string, string>("Input.EndDate", "2024-10-09"),
                new KeyValuePair<string, string>("Input.Collections", "sentinel-1"),
                new KeyValuePair<string, string>("__RequestVerificationToken", antiForgeryToken)
            ]));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(
            $"/selections/{createdSelectionId:D}/purchase?offerId=offer-fixture-s1-001",
            response.Headers.Location?.OriginalString);
        Assert.Single(factory.CreationService.Requests);
    }

    [Fact]
    public async Task PostCreate_WhenArbitraryFixtureRequestHasOneCollection_RedirectsToSeparatePurchasePage()
    {
        var createdSelectionId = Guid.Parse("7e727775-24cb-49e6-9cf5-7e885c43d3e5");
        factory.CreationService.Reset(SelectionCreationResult.Created(createdSelectionId));
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "buyer-a");
        var antiForgeryToken = await GetAntiForgeryTokenAsync(client);

        var response = await client.PostAsync(
            "/selections/new?handler=create",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>(
                    "Input.AoiGeoJson",
                    WebSelectionFixtureLoader.LoadGeometry("selection-valid-s1")),
                new KeyValuePair<string, string>("Input.StartDate", "2026-09-27"),
                new KeyValuePair<string, string>("Input.EndDate", "2026-10-27"),
                new KeyValuePair<string, string>("Input.Collections", "sentinel-1"),
                new KeyValuePair<string, string>("__RequestVerificationToken", antiForgeryToken)
            ]));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(
            $"/selections/{createdSelectionId:D}/purchase?offerId=offer-fixture-demonstration-{createdSelectionId:N}-s1",
            response.Headers.Location?.OriginalString);
        var capturedRequest = Assert.Single(factory.CreationService.Requests);
        Assert.Equal(new DateOnly(2026, 9, 27), capturedRequest.DateRange.Start);
        Assert.Equal(new DateOnly(2026, 10, 27), capturedRequest.DateRange.End);
        Assert.Equal(["sentinel-1"], capturedRequest.Collections.Values);
    }

    [Fact]
    public async Task PostCreate_WhenAnalystDraftIsValid_CreatesASelectionFromTrustedAnalystIdentity()
    {
        factory.CreationService.Reset();
        using var client = CreateNoRedirectClient();
        await SignInAsync(client, "analyst-a");
        var antiForgeryToken = await GetAntiForgeryTokenAsync(client);

        var response = await client.PostAsync(
            "/selections/new?handler=create",
            new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>(
                    "Input.AoiGeoJson",
                    WebSelectionFixtureLoader.LoadGeometry("selection-valid-s1")),
                new KeyValuePair<string, string>("Input.StartDate", "2024-09-09"),
                new KeyValuePair<string, string>("Input.EndDate", "2024-10-09"),
                new KeyValuePair<string, string>("Input.Collections", "sentinel-1"),
                new KeyValuePair<string, string>("__RequestVerificationToken", antiForgeryToken)
            ]));
        var capturedRequest = Assert.Single(factory.CreationService.Requests);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(new RequestingUser("analyst-a", "org-alpha", PlatformRole.MaritimeAnalyst), capturedRequest.RequestingUser);
        Assert.Equal(["sentinel-1"], capturedRequest.Collections.Values);
    }

    private HttpClient CreateNoRedirectClient() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false
    });

    private sealed class LiveSelectionFactory(bool enabled) : SelectionCreationWebFactory
    {
        protected override IReadOnlyCollection<KeyValuePair<string, string?>> AdditionalConfiguration =>
        [
            new("SourcePolicy:Mode", "Live"),
            new("SourcePolicy:LiveEnabled", "true"),
            new("SourcePolicy:Sentinel2Enabled", enabled.ToString()),
            new("DemoRegistration:Enabled", "false"),
            new("Copernicus:ClientId", "test"),
            new("Copernicus:ClientSecret", "test"),
            new("Copernicus:PreviewRoot", Path.GetTempPath())
        ];
    }

    private async Task SignInAsync(HttpClient client, string userId, string? password = null)
    {
        var antiForgeryToken = await GetAntiForgeryTokenAsync(client, "/account/login?returnUrl=%2Fselections%2Fnew");

        var response = await client.PostAsync(
            "/account/login?returnUrl=%2Fselections%2Fnew",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.UserId"] = userId,
                ["Input.Password"] = password ?? factory.FixturePassword,
                ["__RequestVerificationToken"] = antiForgeryToken
            }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static async Task<string> GetAntiForgeryTokenAsync(HttpClient client, string path = "/selections/new")
    {
        var page = await client.GetAsync(path);
        var html = await page.Content.ReadAsStringAsync();
        var match = Regex.Match(
            html,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"(?<token>[^\"]+)\"",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.True(match.Success, "Expected the form to include an anti-forgery token.");
        return WebUtility.HtmlDecode(match.Groups["token"].Value);
    }
}
