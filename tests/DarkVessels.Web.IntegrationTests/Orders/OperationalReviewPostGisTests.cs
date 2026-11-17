using System.Net;
using System.Text.RegularExpressions;
using DarkVessels.Domain.Checkout;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Web.IntegrationTests.Checkout;
using DarkVessels.Web.IntegrationTests.Selections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Web.IntegrationTests.Orders;

[Collection("WebPostGIS")]
public sealed class OperationalReviewPostGisTests(PostGisCheckoutWebFactory factory)
    : IClassFixture<PostGisCheckoutWebFactory>
{
    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task PostOperationalReview_WhenSameOrganisationAnalystReviewsCompletedOrder_PersistsItSeparatelyAndShowsTheStatusToAuthorisedUsers()
    {
        await PostGisCheckoutWebFactory.ResetCompletedResultAsync();
        var reviewPath = ReviewPath(PostGisCheckoutWebFactory.CompletedResultOrderId);
        using var analystClient = CreateNoRedirectClient();
        await SignInAsync(analystClient, "analyst-a", reviewPath);
        var reviewGet = await analystClient.GetAsync(reviewPath);
        var reviewGetHtml = await reviewGet.Content.ReadAsStringAsync();
        var antiForgeryToken = ExtractHiddenInput(reviewGetHtml, "__RequestVerificationToken");

        var postResponse = await analystClient.PostAsync(
            reviewPath,
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Status"] = nameof(OperationalReviewStatus.Usable),
                ["__RequestVerificationToken"] = antiForgeryToken
            }));
        var recordedResponse = await analystClient.GetAsync(reviewPath);
        var recordedHtml = await recordedResponse.Content.ReadAsStringAsync();

        await using var database = new DataSelectionDbContext(
            DataSelectionDbContextOptions.CreateForPostgres(WebPostGisTestProfile.GetRequiredConnectionString()));
        var order = await database.PurchaseOrders
            .AsNoTracking()
            .Include(item => item.Investigation)
            .ThenInclude(investigation => investigation.Result)
            .Include(item => item.OperationalReview)
            .SingleAsync(item => item.Id == PostGisCheckoutWebFactory.CompletedResultOrderId);
        var review = Assert.IsType<OperationalReview>(order.OperationalReview);

        using var buyerClient = CreateNoRedirectClient();
        await SignInAsync(buyerClient, "buyer-a", OrderPath(PostGisCheckoutWebFactory.CompletedResultOrderId));
        var buyerOrderResponse = await buyerClient.GetAsync(OrderPath(PostGisCheckoutWebFactory.CompletedResultOrderId));
        var buyerOrderHtml = await buyerOrderResponse.Content.ReadAsStringAsync();
        var buyerReviewResponse = await buyerClient.GetAsync(reviewPath);

        Assert.Equal(HttpStatusCode.OK, reviewGet.StatusCode);
        Assert.Contains("id=\"operational-review-preview\"", reviewGetHtml, StringComparison.Ordinal);
        Assert.Contains("id=\"operational-review-timeline\"", reviewGetHtml, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Redirect, postResponse.StatusCode);
        Assert.Equal(reviewPath, postResponse.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.OK, recordedResponse.StatusCode);
        Assert.Contains("id=\"operational-review-status\">Usable", recordedHtml, StringComparison.Ordinal);
        Assert.Contains("does not alter the acquisition result", recordedHtml, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("analyst-a", review.ReviewerUserId);
        Assert.Equal(OperationalReviewStatus.Usable, review.Status);
        Assert.Equal(TimeSpan.Zero, review.ReviewedAtUtc.Offset);
        Assert.Equal("fixture-result-s1-success", order.Investigation.Result?.ResultId);
        Assert.Equal(HttpStatusCode.OK, buyerOrderResponse.StatusCode);
        Assert.Contains("id=\"order-operational-review-status\"", buyerOrderHtml, StringComparison.Ordinal);
        Assert.Contains("Usable", buyerOrderHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"order-operational-review\"", buyerOrderHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("analyst-a", buyerOrderHtml, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Redirect, buyerReviewResponse.StatusCode);
        Assert.Equal("/account/access-denied", buyerReviewResponse.Headers.Location?.AbsolutePath, ignoreCase: true);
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

    private static string ReviewPath(Guid orderId) => $"/orders/{orderId:D}/operational-review";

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
