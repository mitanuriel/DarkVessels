using DarkVessels.Domain.Access;
using DarkVessels.Infrastructure.Selections;
using DarkVessels.Web.Identity;
using DarkVessels.Web.Selections;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace DarkVessels.Web.Pages.Selections;

[Authorize(Roles = nameof(PlatformRole.Buyer) + "," + nameof(PlatformRole.MaritimeAnalyst))]
public sealed class NewModel(
    RequestingUserFactory requestingUserFactory,
    SelectionDraftValidator selectionDraftValidator,
    SelectionValidationPolicy selectionValidationPolicy,
    IDataSelectionCreationService selectionCreationService) : PageModel
{
    [BindProperty]
    public SelectionDraftFormInput Input { get; set; } = new();

    public string DisplayName =>
        User.FindFirstValue(DarkVesselsClaimTypes.DisplayName) ?? User.Identity?.Name ?? string.Empty;

    public string OrganisationId { get; private set; } = string.Empty;

    public string Role { get; private set; } = string.Empty;

    public IReadOnlyList<string> AllowedCollections => selectionValidationPolicy.AllowedCollections.Values;

    public IActionResult OnGet()
    {
        var userContextResult = PopulateUserContext(out _);
        return userContextResult ?? Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        var userContextResult = PopulateUserContext(out var requestingUser);
        if (userContextResult is not null)
        {
            return userContextResult;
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

        return RedirectToPage("Details", new { selectionId = creationResult.SelectionId!.Value });
    }

    private IActionResult? PopulateUserContext(out RequestingUser? requestingUser)
    {
        requestingUser = null;

        try
        {
            requestingUser = requestingUserFactory.Create(User);
            OrganisationId = requestingUser.OrganisationId;
            Role = requestingUser.Role.ToString();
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

    private static string ToInputProperty(string field) => field switch
    {
        "aoi" => nameof(SelectionDraftFormInput.AoiGeoJson),
        "startDate" => nameof(SelectionDraftFormInput.StartDate),
        "endDate" => nameof(SelectionDraftFormInput.EndDate),
        "collections" => nameof(SelectionDraftFormInput.Collections),
        _ => string.Empty
    };

    private static string ToDisplayMessage(string code) => code switch
    {
        "aoi_required" => "Select an area of interest.",
        "aoi_invalid_geojson" => "The AOI must be valid GeoJSON.",
        "aoi_unsupported_shape" => "Use one polygon without interior rings.",
        "polygon_too_few_positions" => "The AOI polygon needs at least three vertices.",
        "polygon_not_closed" => "The AOI polygon must be closed.",
        "polygon_insufficient_distinct_vertices" => "The AOI polygon needs at least three distinct vertices.",
        "coordinate_not_finite" or "coordinate_out_of_bounds" => "The AOI coordinates are not valid WGS84 values.",
        "invalid_geometry" => "The AOI polygon is not valid.",
        "area_exceeds_limit" => "The AOI area exceeds the configured limit.",
        "date_invalid" => "Enter a date as YYYY-MM-DD.",
        "end_before_start" => "The end date must not precede the start date.",
        "date_range_exceeds_limit" => "The date range exceeds the configured limit.",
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
