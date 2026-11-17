using System.Net;
using System.Text.RegularExpressions;
using DarkVessels.Domain.Investigations;
using DarkVessels.Web.IntegrationTests.Checkout;
using DarkVessels.Web.IntegrationTests.Selections;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DarkVessels.Web.IntegrationTests.Results;

[Collection("WebPostGIS")]
public sealed class ResultDetailsPostGisTests(PostGisCheckoutWebFactory factory)
    : IClassFixture<PostGisCheckoutWebFactory>
{
    private static readonly Guid UnknownOrderId = Guid.Parse("a69ef17f-89b3-4c43-a4a5-b401055aaa72");

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task GetResult_WhenBuyerOrSameOrganisationAnalystReadsCompletedOrder_RendersTheProtectedResult()
    {
        await PostGisCheckoutWebFactory.ResetCompletedResultAsync();
        using var buyerClient = CreateNoRedirectClient();
        using var analystClient = CreateNoRedirectClient();
        var resultPath = ResultPath(PostGisCheckoutWebFactory.CompletedResultOrderId);
        await SignInAsync(buyerClient, "buyer-a", resultPath);
        await SignInAsync(analystClient, "analyst-a", resultPath);

        var buyerResponse = await buyerClient.GetAsync(resultPath);
        var analystResponse = await analystClient.GetAsync(resultPath);
        var buyerHtml = await buyerResponse.Content.ReadAsStringAsync();
        var analystHtml = await analystResponse.Content.ReadAsStringAsync();
        var previewResponse = await buyerClient.GetAsync(PreviewPath(PostGisCheckoutWebFactory.CompletedResultOrderId));
        var previewBody = await previewResponse.Content.ReadAsStringAsync();
        var analystPreviewResponse = await analystClient.GetAsync(
            PreviewPath(PostGisCheckoutWebFactory.CompletedResultOrderId));
        var analystPreviewBody = await analystPreviewResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, buyerResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, analystResponse.StatusCode);
        Assert.Contains("id=\"result-fulfilment-status\">Succeeded", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("fixture-s2-result-review", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("2024-09-09", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("2024-10-09", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("Simulated fixture processing; no vessel-detection model was run.", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"result-map\"", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("data-marker-json=", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("marker-demo-001", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("marker-demo-002", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("56.004", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("10.003", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("Simulated demo marker", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"result-map\"", analystHtml, StringComparison.Ordinal);
        Assert.Contains("marker-demo-001", analystHtml, StringComparison.Ordinal);
        Assert.Contains("marker-demo-002", analystHtml, StringComparison.Ordinal);
        Assert.Contains("Simulated demo marker", analystHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture://", buyerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("markers-fixture-s1-success", buyerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture-result-s1-success", buyerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("markers-fixture-s1-success", analystHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture-result-s1-success", analystHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", buyerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", buyerHtml, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, previewResponse.StatusCode);
        Assert.Equal("image/svg+xml", previewResponse.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Simulated data — not a vessel-detection result", previewBody, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, analystPreviewResponse.StatusCode);
        Assert.Equal("image/svg+xml", analystPreviewResponse.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Simulated data — not a vessel-detection result", analystPreviewBody, StringComparison.Ordinal);
    }

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task GetResult_WhenBuyerOrSameOrganisationAnalystReadsCompletedLiveOrder_RendersSafeLiveContextOnly()
    {
        await PostGisCheckoutWebFactory.ResetLiveResultAsync();
        using var buyerClient = CreateNoRedirectClient();
        using var analystClient = CreateNoRedirectClient();
        using var unownedBuyerClient = CreateNoRedirectClient();
        var resultPath = ResultPath(PostGisCheckoutWebFactory.LiveResultOrderId);
        await SignInAsync(buyerClient, "buyer-a", resultPath);
        await SignInAsync(analystClient, "analyst-a", resultPath);
        await SignInAsync(unownedBuyerClient, "buyer-b", resultPath);

        var buyerResponse = await buyerClient.GetAsync(resultPath);
        var analystResponse = await analystClient.GetAsync(resultPath);
        var previewResponse = await buyerClient.GetAsync(PreviewPath(PostGisCheckoutWebFactory.LiveResultOrderId));
        var unownedResponse = await unownedBuyerClient.GetAsync(resultPath);
        var buyerHtml = await buyerResponse.Content.ReadAsStringAsync();
        var analystHtml = await analystResponse.Content.ReadAsStringAsync();
        var previewBody = await previewResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, buyerResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, analystResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, previewResponse.StatusCode);
        Assert.Contains("<h1>Live Sentinel-1 preview result</h1>", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"result-source-mode\">live", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("S1A_IW_GRDH_1SDV_20240919T101500_20240919T101525_055555_06ABCDE_1234", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"result-live-analysis-notice\"", buyerHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"result-preview-unavailable\"", buyerHtml, StringComparison.Ordinal);
        Assert.Contains(InvestigationResult.SafeLiveProcessingSummary, buyerHtml, StringComparison.Ordinal);
        Assert.Contains("<h1>Live Sentinel-1 preview result</h1>", analystHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"result-simulation-notice\"", buyerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"result-simulated-summary\"", buyerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"result-map\"", buyerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("marker-demo-001", buyerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("preview://", buyerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("cdse-preview-", buyerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("preview://", previewBody, StringComparison.Ordinal);
        Assert.DoesNotContain("cdse-preview-", previewBody, StringComparison.Ordinal);
        await AssertSafeNotFoundAsync(unownedResponse);
    }

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task GetResult_WhenBuyerDoesNotOwnTheOrderOrIsCrossOrganisation_ReturnsSafeNotFound()
    {
        await PostGisCheckoutWebFactory.ResetCompletedResultAsync();
        using var sameOrganisationBuyerClient = CreateNoRedirectClient();
        using var crossOrganisationBuyerClient = CreateNoRedirectClient();
        var resultPath = ResultPath(PostGisCheckoutWebFactory.CompletedResultOrderId);
        await SignInAsync(sameOrganisationBuyerClient, "buyer-b", resultPath);
        await SignInAsync(crossOrganisationBuyerClient, "buyer-c", resultPath);

        var unownedResponse = await sameOrganisationBuyerClient.GetAsync(resultPath);
        var unknownResponse = await sameOrganisationBuyerClient.GetAsync(ResultPath(UnknownOrderId));
        var crossOrganisationResponse = await crossOrganisationBuyerClient.GetAsync(resultPath);
        var unownedPreviewResponse = await sameOrganisationBuyerClient.GetAsync(
            PreviewPath(PostGisCheckoutWebFactory.CompletedResultOrderId));
        var unknownPreviewResponse = await sameOrganisationBuyerClient.GetAsync(PreviewPath(UnknownOrderId));
        var crossOrganisationPreviewResponse = await crossOrganisationBuyerClient.GetAsync(
            PreviewPath(PostGisCheckoutWebFactory.CompletedResultOrderId));
        var unownedBody = await AssertSafeNotFoundAsync(unownedResponse);
        var unknownBody = await AssertSafeNotFoundAsync(unknownResponse);
        var crossOrganisationBody = await AssertSafeNotFoundAsync(crossOrganisationResponse);
        var unownedPreviewBody = await AssertSafeNotFoundAsync(unownedPreviewResponse);
        var unknownPreviewBody = await AssertSafeNotFoundAsync(unknownPreviewResponse);
        var crossOrganisationPreviewBody = await AssertSafeNotFoundAsync(crossOrganisationPreviewResponse);

        Assert.Equal(unownedBody, unknownBody);
        Assert.Equal(unownedBody, crossOrganisationBody);
        Assert.Equal(unownedPreviewBody, unknownPreviewBody);
        Assert.Equal(unownedPreviewBody, crossOrganisationPreviewBody);
    }

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task GetResultOrPreview_WhenVisibleOrderFailed_ReturnsSafeNotFoundWhileOrderShowsTerminalState()
    {
        await PostGisCheckoutWebFactory.ResetFailedOrderAsync();
        using var client = CreateNoRedirectClient();
        var resultPath = ResultPath(PostGisCheckoutWebFactory.FailedOrderId);
        await SignInAsync(client, "buyer-a", resultPath);

        var resultResponse = await client.GetAsync(resultPath);
        var previewResponse = await client.GetAsync(PreviewPath(PostGisCheckoutWebFactory.FailedOrderId));
        var orderResponse = await client.GetAsync(OrderPath(PostGisCheckoutWebFactory.FailedOrderId));
        var resultBody = await AssertSafeNotFoundAsync(resultResponse);
        var previewBody = await AssertSafeNotFoundAsync(previewResponse);
        var orderHtml = await orderResponse.Content.ReadAsStringAsync();

        Assert.DoesNotContain("source_request_timed_out", resultBody, StringComparison.Ordinal);
        Assert.DoesNotContain("timeout", resultBody, StringComparison.Ordinal);
        Assert.DoesNotContain("source_request_timed_out", previewBody, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, orderResponse.StatusCode);
        Assert.Contains("id=\"order-fulfilment-status\">Failed", orderHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"order-fulfilment-status\">Queued", orderHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("source_request_timed_out", orderHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", orderHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", orderHtml, StringComparison.Ordinal);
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

    private static async Task<string> AssertSafeNotFoundAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("fixture-s2-result-review", body, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture://", body, StringComparison.Ordinal);
        Assert.DoesNotContain("preview://", body, StringComparison.Ordinal);
        Assert.DoesNotContain("cdse-preview-", body, StringComparison.Ordinal);
        Assert.DoesNotContain("markers-fixture-s1-success", body, StringComparison.Ordinal);
        Assert.DoesNotContain("buyer-a", body, StringComparison.Ordinal);
        Assert.DoesNotContain("org-alpha", body, StringComparison.Ordinal);
        Assert.DoesNotContain("result-preview", body, StringComparison.Ordinal);
        return body;
    }

    private static string ResultPath(Guid orderId) => $"/results/{orderId:D}";

    private static string PreviewPath(Guid orderId) => $"{ResultPath(orderId)}/preview";

    private static string OrderPath(Guid orderId) => $"/orders/{orderId:D}";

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
