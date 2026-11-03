using DarkVessels.Domain.Selections;
using DarkVessels.Infrastructure.IntegrationTests;
using DarkVessels.Infrastructure.Selections;

namespace DarkVessels.Infrastructure.IntegrationTests.Selections;

[Collection("PostGIS")]
public sealed class PostGisAoiValidatorTests
{
    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ValidateAsync_WhenApprovedFixtureAoiIsTopologicallyValidAndWithinConfiguredArea_AcceptsIt()
    {
        var validator = CreateValidator();

        var result = await validator.ValidateAsync(
            SpatialFixtureLoader.LoadStructuralPolygon("selection-valid-s1"),
            SpatialFixtureLoader.LoadApprovedAoiAreaLimit());

        Assert.True(result.IsValid);
        Assert.Null(result.Error);
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ValidateAsync_WhenFixtureAoiSelfIntersects_RejectsGeometryBeforeAreaLimit()
    {
        var approvedLimit = SpatialFixtureLoader.LoadApprovedAoiAreaLimit();
        var deliberatelyTinyLimit = new AoiAreaLimit(approvedLimit.MaximumSquareKilometres / 1_000_000d);
        var validator = CreateValidator();

        var result = await validator.ValidateAsync(
            SpatialFixtureLoader.LoadStructuralPolygon("selection-invalid-bowtie"),
            deliberatelyTinyLimit);

        AssertInvalid(result, "invalid_geometry");
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ValidateAsync_WhenFixtureAoiExceedsConfiguredArea_RejectsTheBound()
    {
        var validator = CreateValidator();

        var result = await validator.ValidateAsync(
            SpatialFixtureLoader.LoadStructuralPolygon("selection-over-area"),
            SpatialFixtureLoader.LoadApprovedAoiAreaLimit());

        AssertInvalid(result, "area_exceeds_limit");
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ValidateAsync_WhenValidFixtureAoiExceedsSmallerConfiguredArea_RejectsTheBound()
    {
        var approvedLimit = SpatialFixtureLoader.LoadApprovedAoiAreaLimit();
        var smallerLimit = new AoiAreaLimit(approvedLimit.MaximumSquareKilometres / 1_000d);
        var validator = CreateValidator();

        var result = await validator.ValidateAsync(
            SpatialFixtureLoader.LoadStructuralPolygon("selection-valid-s1"),
            smallerLimit);

        AssertInvalid(result, "area_exceeds_limit");
    }

    private static PostGisAoiValidator CreateValidator() =>
        new(PostGisTestProfile.GetRequiredConnectionString());

    private static void AssertInvalid(SpatialPolygonValidationResult result, string expectedCode)
    {
        Assert.False(result.IsValid);
        var error = Assert.IsType<SpatialPolygonValidationError>(result.Error);
        Assert.Equal("aoi", error.Field);
        Assert.Equal(expectedCode, error.Code);
    }
}
