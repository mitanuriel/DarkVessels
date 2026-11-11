using DarkVessels.Domain.Access;
using DarkVessels.Infrastructure.Operations;
using DarkVessels.Web.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DarkVessels.Web.Pages.Operations;

[Authorize(Roles = nameof(PlatformRole.PlatformOperator))]
public sealed class DetailsModel(
    RequestingUserFactory requestingUserFactory,
    IOperationalRecordReadService operationalRecordReadService) : PageModel
{
    public OperationalRecordView? Record { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid correlationId, CancellationToken cancellationToken)
    {
        if (correlationId == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var requester = requestingUserFactory.Create(User);
            Record = await operationalRecordReadService.FindForOperatorAsync(
                correlationId,
                requester,
                cancellationToken);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        return Record is null ? NotFound() : Page();
    }
}
