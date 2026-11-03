using DarkVessels.Domain.Access;
using DarkVessels.Infrastructure.Access;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Web.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DarkVessels.Web.Pages.Selections;

[Authorize(Roles = nameof(PlatformRole.Buyer) + "," + nameof(PlatformRole.MaritimeAnalyst))]
public sealed class DetailsModel(
    RequestingUserFactory requestingUserFactory,
    DataSelectionReadService dataSelectionReadService) : PageModel
{
    public PersistedDataSelection? Selection { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid selectionId, CancellationToken cancellationToken)
    {
        if (selectionId == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var requestingUser = requestingUserFactory.Create(User);
            Selection = await dataSelectionReadService.FindVisibleAsync(
                selectionId,
                requestingUser,
                cancellationToken);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        return Selection is null ? NotFound() : Page();
    }
}
