using DarkVessels.Domain.Access;
using DarkVessels.Domain.Sources;
using DarkVessels.Infrastructure.Offers;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Selections;
using DarkVessels.Web.Identity;
using DarkVessels.Web.Selections;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NetTopologySuite.Geometries;

namespace DarkVessels.Web.Pages.Selections;

[Authorize(Roles = nameof(PlatformRole.Buyer) + "," + nameof(PlatformRole.MaritimeAnalyst))]
public sealed class NewModel(
    RequestingUserFactory requestingUserFactory,
    DarkVessels.Domain.Selections.AoiAreaLimit areaLimit,
    SelectionDraftValidator selectionDraftValidator,
    SelectionValidationPolicy selectionValidationPolicy,
    SourcePolicySnapshot sourcePolicySnapshot,
    IDataSelectionOfferDiscoveryService offerDiscoveryService,
    IDataSelectionCreationService selectionCreationService) : PageModel
{
    [BindProperty]
    public SelectionDraftFormInput Input { get; set; } = new();

    public IReadOnlyList<string> AllowedCollections => selectionValidationPolicy.AllowedCollections.Values;

    public double MaximumArea => areaLimit.MaximumSquareKilometres;

    public bool IsLive => sourcePolicySnapshot.Mode == "live";

    public int MaximumInclusiveDays => selectionValidationPolicy.DateRangeLimit.MaximumInclusiveDays;

    public IActionResult OnGet()
    {
        var userContextResult = PopulateUserContext(out _);
        if (IsLive && AllowedCollections.Contains("sentinel-1"))
        {
            Input.Collections = ["sentinel-1"];
        }

        return userContextResult ?? Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        var userContextResult = PopulateUserContext(out var requestingUser);
        if (userContextResult is not null)
        {
            return userContextResult;
        }

        if (IsLive && Input.Collections.Count != 1)
        {
            ModelState.AddModelError("Input.Collections", "Choose one enabled collection for a live search.");
            return Page();
        }

        var validationResult = selectionDraftValidator.Validate(new SelectionDraftInput(
            Input.AoiGeoJson,
            Input.StartDate,
            Input.EndDate,
            Input.Collections));
        if (!validationResult.IsValid)
        {
            AddErrors(validationResult.Errors);
            return Page();
        }

        if (IsLive && validationResult.Value!.AreaOfInterest.Positions.Count > 512)
        {
            ModelState.AddModelError("Input.AoiGeoJson", "Use at most 512 positions including polygon closure.");
            return Page();
        }

        SelectionCreationResult creationResult;
        try
        {
            creationResult = await selectionCreationService.CreateAsync(
                new SelectionCreationRequest(
                    requestingUser!,
                    validationResult.Value!.AreaOfInterest,
                    validationResult.Value.DateRange,
                    validationResult.Value.Collections),
                cancellationToken);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        if (!creationResult.IsCreated)
        {
            AddErrors([new SelectionDraftValidationError(
                creationResult.Error!.Field,
                creationResult.Error.Code)]);
            return Page();
        }

        var selectionId = creationResult.SelectionId!.Value;
        if (IsLive)
        {
            return RedirectToPage("Details", new { selectionId });
        }

        var offers = offerDiscoveryService
            .Discover(CreateOfferDiscoverySelection(
                selectionId,
                requestingUser!,
                validationResult.Value))
            .Offers;

        return offers.Count == 1
            ? RedirectToPage("Checkout", new { selectionId, offerId = offers[0].OfferId })
            : RedirectToPage("Details", new { selectionId });
    }

    private IActionResult? PopulateUserContext(out RequestingUser? requestingUser)
    {
        requestingUser = null;

        try
        {
            requestingUser = requestingUserFactory.Create(User);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        return null;
    }

    private void AddErrors(IEnumerable<SelectionDraftValidationError> errors)
    {
        foreach (var error in errors)
        {
            ModelState.AddModelError($"Input.{ToInputProperty(error.Field)}", ToDisplayMessage(error.Code));
        }
    }

    private PersistedDataSelection CreateOfferDiscoverySelection(
        Guid selectionId,
        RequestingUser requestingUser,
        ValidatedSelectionDraft draft)
    {
        var geometryFactory = new GeometryFactory(new PrecisionModel(), srid: 4326);

        return new PersistedDataSelection
        {
            Id = selectionId,
            OwnerUserId = requestingUser.UserId,
            OrganisationId = requestingUser.OrganisationId,
            SourceMode = sourcePolicySnapshot.Mode,
            StartDate = draft.DateRange.Start,
            EndDate = draft.DateRange.End,
            RequestedCollections = draft.Collections.Values.ToArray(),
            AreaOfInterest = geometryFactory.CreatePolygon(
                draft.AreaOfInterest.Positions
                    .Select(position => new Coordinate(position.Longitude, position.Latitude))
                    .ToArray())
        };
    }

    private static string ToInputProperty(string field) => field switch
    {
        "aoi" => nameof(SelectionDraftFormInput.AoiGeoJson),
        "startDate" => nameof(SelectionDraftFormInput.StartDate),
        "endDate" => nameof(SelectionDraftFormInput.EndDate),
        "collections" => nameof(SelectionDraftFormInput.Collections),
        _ => string.Empty
    };

    private string ToDisplayMessage(string code) => code switch
    {
        "aoi_required" => "Select an area of interest.",
        "aoi_invalid_geojson" => "The AOI must be valid GeoJSON.",
        "aoi_unsupported_shape" => "Use one polygon without interior rings.",
        "polygon_too_few_positions" => "The AOI polygon needs at least three vertices.",
        "polygon_not_closed" => "The AOI polygon must be closed.",
        "polygon_insufficient_distinct_vertices" => "The AOI polygon needs at least three distinct vertices.",
        "coordinate_not_finite" or "coordinate_out_of_bounds" => "The AOI coordinates are not valid WGS84 values.",
        "invalid_geometry" => "The AOI polygon is not valid.",
        "area_exceeds_limit" => $"Your selected area exceeds {MaximumArea} km². Zoom in and draw a smaller area.",
        "date_invalid" => "Enter a date as YYYY-MM-DD.",
        "end_before_start" => "The end date must not precede the start date.",
        "date_range_exceeds_limit" =>
            $"Choose a date range of {MaximumInclusiveDays} days or fewer, including both dates.",
        "collections_required" => "Select at least one collection.",
        "collection_not_supported" => "Select a supported collection.",
        "collection_duplicate" => "Select each collection only once.",
        _ => "The selection draft is not valid."
    };
}

public sealed class SelectionDraftFormInput
{
    public string? AoiGeoJson { get; set; }

    public string? StartDate { get; set; }

    public string? EndDate { get; set; }

    public List<string> Collections { get; set; } = [];
}
