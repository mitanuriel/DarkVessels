using DarkVessels.Domain.Access;
using DarkVessels.Infrastructure.Access;
using DarkVessels.Infrastructure.Offers;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Web.Identity;
using DarkVessels.Web.Selections;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DarkVessels.Web.Pages.Selections;

[Authorize(Roles = nameof(PlatformRole.Buyer) + "," + nameof(PlatformRole.MaritimeAnalyst))]
public sealed class DetailsModel(
    RequestingUserFactory requestingUserFactory,
    IDataSelectionReadService dataSelectionReadService,
    IDataSelectionOfferDiscoveryService offerDiscoveryService,
    SelectionReviewAoiGeoJsonSerializer selectionReviewAoiGeoJsonSerializer) : PageModel
{
    public PersistedDataSelection? Selection { get; private set; }

    public string? AoiGeoJson { get; private set; }

    public FixtureOfferSearchResult? OfferSearch { get; private set; }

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

        if (Selection is null)
        {
            return NotFound();
        }

        OfferSearch = await offerDiscoveryService.DiscoverAsync(Selection, cancellationToken);

        AoiGeoJson = selectionReviewAoiGeoJsonSerializer
            .TrySerialize(Selection.AreaOfInterest)
            .GeoJson;

        return Page();
    }
}
