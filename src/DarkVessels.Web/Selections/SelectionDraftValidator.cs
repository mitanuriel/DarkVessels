using System.Globalization;
using DarkVessels.Domain.Selections;

namespace DarkVessels.Web.Selections;

/// <summary>
/// Composes web-input translation with the independent domain policies before any
/// future persistence, offer search, checkout, or work-queue operation is allowed.
/// </summary>
public sealed class SelectionDraftValidator(
    GeoJsonPolygonInputParser geoJsonPolygonInputParser,
    SelectionValidationPolicy policy)
{
    public SelectionDraftValidationResult Validate(SelectionDraftInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new List<SelectionDraftValidationError>();

        var polygonResult = geoJsonPolygonInputParser.TryParse(input.AoiGeoJson);
        if (!polygonResult.IsValid)
        {
            errors.Add(ToValidationError(polygonResult.Error!));
        }

        DateRange? dateRange = null;
        if (TryParseDate(input.StartDate, "startDate", errors, out var startDate) &&
            TryParseDate(input.EndDate, "endDate", errors, out var endDate))
        {
            var dateRangeResult = DateRange.TryCreate(startDate, endDate, policy.DateRangeLimit);
            if (dateRangeResult.IsValid)
            {
                dateRange = dateRangeResult.Value;
            }
            else
            {
                errors.Add(ToValidationError(dateRangeResult.Error!));
            }
        }

        var collectionsResult = RequestedCollections.TryCreate(
            input.Collections,
            policy.AllowedCollections);
        if (!collectionsResult.IsValid)
        {
            errors.Add(ToValidationError(collectionsResult.Error!));
        }

        if (errors.Count != 0)
        {
            return SelectionDraftValidationResult.Invalid(errors);
        }

        return SelectionDraftValidationResult.Valid(
            new ValidatedSelectionDraft(
                polygonResult.Value!,
                dateRange!,
                collectionsResult.Value!));
    }

    private static bool TryParseDate(
        string? value,
        string field,
        ICollection<SelectionDraftValidationError> errors,
        out DateOnly parsedDate)
    {
        parsedDate = default;

        if (string.IsNullOrWhiteSpace(value) ||
            !DateOnly.TryParseExact(
                value,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out parsedDate))
        {
            errors.Add(new SelectionDraftValidationError(field, "date_invalid"));
            return false;
        }

        return true;
    }

    private static SelectionDraftValidationError ToValidationError(PolygonInputValidationError error) =>
        new(error.Field, error.Code);

    private static SelectionDraftValidationError ToValidationError(DateRangeValidationError error) =>
        new(error.Field, error.Code);

    private static SelectionDraftValidationError ToValidationError(RequestedCollectionsValidationError error) =>
        new(error.Field, error.Code);
}

public sealed class SelectionValidationPolicy
{
    public SelectionValidationPolicy(DateRangeLimit dateRangeLimit, AllowedCollections allowedCollections)
    {
        ArgumentNullException.ThrowIfNull(dateRangeLimit);
        ArgumentNullException.ThrowIfNull(allowedCollections);

        DateRangeLimit = dateRangeLimit;
        AllowedCollections = allowedCollections;
    }

    public DateRangeLimit DateRangeLimit { get; }

    public AllowedCollections AllowedCollections { get; }
}

public sealed record SelectionDraftInput(
    string? AoiGeoJson,
    string? StartDate,
    string? EndDate,
    IReadOnlyList<string>? Collections);

public sealed record ValidatedSelectionDraft(
    Wgs84PolygonInput AreaOfInterest,
    DateRange DateRange,
    RequestedCollections Collections);

public sealed class SelectionDraftValidationResult
{
    private SelectionDraftValidationResult(
        ValidatedSelectionDraft? value,
        IReadOnlyList<SelectionDraftValidationError> errors)
    {
        Value = value;
        Errors = errors;
    }

    public ValidatedSelectionDraft? Value { get; }

    public IReadOnlyList<SelectionDraftValidationError> Errors { get; }

    public bool IsValid => Value is not null;

    public static SelectionDraftValidationResult Valid(ValidatedSelectionDraft value) =>
        new(value, Array.Empty<SelectionDraftValidationError>());

    public static SelectionDraftValidationResult Invalid(
        IEnumerable<SelectionDraftValidationError> errors) =>
        new(null, Array.AsReadOnly(errors.ToArray()));
}

public sealed record SelectionDraftValidationError(string Field, string Code);
