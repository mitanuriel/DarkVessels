using DarkVessels.Domain.Selections;
using DarkVessels.Web.Selections;

namespace DarkVessels.Web.IntegrationTests.Selections;

public sealed class SelectionDraftValidatorTests
{
    private readonly SelectionDraftValidator _validator = new(
        new GeoJsonPolygonInputParser(),
        new SelectionValidationPolicy(
            new DateRangeLimit(maximumInclusiveDays: 31),
            new AllowedCollections(["sentinel-1", "sentinel-2"])));

    [Fact]
    public void Validate_WhenFixtureDraftIsValid_ReturnsTypedCanonicalDraft()
    {
        var result = _validator.Validate(new SelectionDraftInput(
            AoiGeoJson: WebSelectionFixtureLoader.LoadGeometry("selection-valid-s1"),
            StartDate: "2024-09-09",
            EndDate: "2024-10-09",
            Collections: ["sentinel-2", "sentinel-1"]));

        var draft = Assert.IsType<ValidatedSelectionDraft>(result.Value);
        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Equal(new DateOnly(2024, 9, 9), draft.DateRange.Start);
        Assert.Equal(new DateOnly(2024, 10, 9), draft.DateRange.End);
        Assert.Equal(["sentinel-1", "sentinel-2"], draft.Collections.Values);
        Assert.Equal(new Wgs84Position(10, 56), draft.AreaOfInterest.Positions[0]);
    }

    [Fact]
    public void Validate_WhenAoiDateAndCollectionAreInvalid_ReturnsOneSafeErrorForEachField()
    {
        var result = _validator.Validate(new SelectionDraftInput(
            AoiGeoJson: "not-json",
            StartDate: "2024-10-10",
            EndDate: "2024-09-09",
            Collections: ["sentinel-3"]));

        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        Assert.Equal(
        [
            new SelectionDraftValidationError("aoi", "aoi_invalid_geojson"),
            new SelectionDraftValidationError("endDate", "end_before_start"),
            new SelectionDraftValidationError("collections", "collection_not_supported")
        ], result.Errors);
    }

    [Fact]
    public void Validate_WhenDateExceedsConfiguredInclusiveLimit_ReturnsEndDateError()
    {
        var result = _validator.Validate(new SelectionDraftInput(
            AoiGeoJson: WebSelectionFixtureLoader.LoadGeometry("selection-valid-s1"),
            StartDate: "2024-09-09",
            EndDate: "2024-10-10",
            Collections: ["sentinel-1"]));

        AssertInvalid(result, "endDate", "date_range_exceeds_limit");
    }

    [Fact]
    public void Validate_WhenDateCannotBeParsed_ReturnsTheRelevantDateFieldError()
    {
        var result = _validator.Validate(new SelectionDraftInput(
            AoiGeoJson: WebSelectionFixtureLoader.LoadGeometry("selection-valid-s1"),
            StartDate: "09-09-2024",
            EndDate: "2024-10-09",
            Collections: ["sentinel-1"]));

        AssertInvalid(result, "startDate", "date_invalid");
    }

    [Fact]
    public void Validate_WhenNoCollectionIsSelected_ReturnsCollectionFieldError()
    {
        var result = _validator.Validate(new SelectionDraftInput(
            AoiGeoJson: WebSelectionFixtureLoader.LoadGeometry("selection-valid-s1"),
            StartDate: "2024-09-09",
            EndDate: "2024-10-09",
            Collections: []));

        AssertInvalid(result, "collections", "collections_required");
    }

    private static void AssertInvalid(
        SelectionDraftValidationResult result,
        string expectedField,
        string expectedCode)
    {
        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        var error = Assert.Single(result.Errors);
        Assert.Equal(expectedField, error.Field);
        Assert.Equal(expectedCode, error.Code);
    }
}
