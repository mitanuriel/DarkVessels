using DarkVessels.Domain.Access;
using DarkVessels.Infrastructure.Orders;
using DarkVessels.Web.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DarkVessels.Web.Pages.Orders;

[Authorize(Roles = nameof(PlatformRole.Buyer) + "," + nameof(PlatformRole.MaritimeAnalyst))]
public sealed class IndexModel(
    RequestingUserFactory requestingUserFactory,
    IPurchaseOrderReadService purchaseOrderReadService) : PageModel
{
    public IReadOnlyList<VisiblePurchaseOrderSummary> Orders { get; private set; } = [];

    public string Heading { get; private set; } = "Orders";

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        RequestingUser requester;
        try
        {
            requester = requestingUserFactory.Create(User);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        Heading = requester.Role == PlatformRole.Buyer
            ? "My orders"
            : "Organisation orders";
        Orders = await purchaseOrderReadService.ListVisibleAsync(requester, cancellationToken);
        return Page();
    }
}
