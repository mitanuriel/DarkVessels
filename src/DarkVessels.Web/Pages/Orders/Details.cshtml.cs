using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Infrastructure.Orders;
using DarkVessels.Web.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DarkVessels.Web.Pages.Orders;

[Authorize(Roles = nameof(PlatformRole.Buyer) + "," + nameof(PlatformRole.MaritimeAnalyst))]
public sealed class DetailsModel(
    RequestingUserFactory requestingUserFactory,
    IPurchaseOrderReadService purchaseOrderReadService) : PageModel
{
    public PurchaseOrder? Order { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid orderId, CancellationToken cancellationToken)
    {
        if (orderId == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var requester = requestingUserFactory.Create(User);
            Order = await purchaseOrderReadService.FindVisibleAsync(orderId, requester, cancellationToken);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        return Order is null ? NotFound() : Page();
    }
}
