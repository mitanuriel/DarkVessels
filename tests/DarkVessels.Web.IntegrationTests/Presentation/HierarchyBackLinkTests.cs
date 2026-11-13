using DarkVessels.Web.Navigation;

namespace DarkVessels.Web.IntegrationTests.Presentation;

public sealed class HierarchyBackLinkTests
{
    private static readonly Guid SelectionId = Guid.Parse("80a5e635-c25c-4ba5-9eb2-6db9f1e0f2a5");
    private static readonly Guid OrderId = Guid.Parse("12a91fe4-fd00-46e1-b7d2-bd2e9b12614c");

    public static IEnumerable<object?[]> Routes =>
    [
        ["/Index", null, null, null, null],
        ["/Account/Login", null, null, "/", "Back to home"],
        ["/Account/Register", null, null, "/", "Back to home"],
        ["/Account/AccessDenied", null, null, "/", "Back to home"],
        ["/Selections/New", null, null, "/", "Back to home"],
        ["/Selections/Details", SelectionId, null, "/selections/new", "Back to new request"],
        ["/Selections/Checkout", SelectionId, null, "/selections/new", "Back to new request"],
        ["/Orders/Index", null, null, "/", "Back to home"],
        ["/Orders/Details", null, OrderId, "/orders", "Back to orders"],
        ["/Results/Details", null, OrderId, $"/orders/{OrderId:D}", "Back to order"],
        ["/Results/Preview", null, OrderId, $"/results/{OrderId:D}", "Back to result"],
        ["/Operations/Details", null, null, "/", "Back to home"],
        ["/Unknown", null, null, "/", "Back to home"]
    ];

    [Theory]
    [MemberData(nameof(Routes))]
    public void Resolve_WhenPageHasAPreviousHierarchyLevel_ReturnsTheSafeParent(
        string page,
        object? selectionId,
        object? orderId,
        string? expectedHref,
        string? expectedLabel)
    {
        var link = HierarchyBackLink.Resolve(page, selectionId, orderId);

        if (expectedHref is null)
        {
            Assert.Null(link);
            return;
        }

        Assert.NotNull(link);
        Assert.Equal(expectedHref, link.Href);
        Assert.Equal(expectedLabel, link.Label);
    }

    [Fact]
    public void Resolve_WhenCheckoutRouteDoesNotContainAGuid_ReturnsTheNewRequestParent()
    {
        var link = HierarchyBackLink.Resolve("/Selections/Checkout", "not-a-guid", null);

        Assert.NotNull(link);
        Assert.Equal("/selections/new", link.Href);
        Assert.Equal("Back to new request", link.Label);
    }
}
