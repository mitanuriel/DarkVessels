using DarkVessels.Domain.Selections;

namespace DarkVessels.Domain.Tests.Selections;

public sealed class RequestedCollectionsTests
{
    [Fact]
    public void TryCreate_WhenNoCollectionListIsProvided_ReturnsCollectionsFieldError()
    {
        var result = RequestedCollections.TryCreate(
            collectionIds: null,
            allowedCollections: CollectionFixtureConfiguration.LoadAllowedCollections());

        AssertInvalid(result, "collections_required");
    }

    [Fact]
    public void TryCreate_WhenNoCollectionsAreRequested_ReturnsCollectionsFieldError()
    {
        var result = RequestedCollections.TryCreate(
            collectionIds: [],
            allowedCollections: CollectionFixtureConfiguration.LoadAllowedCollections());

        AssertInvalid(result, "collections_required");
    }

    [Fact]
    public void TryCreate_WhenOneFixtureCollectionIsRequested_ReturnsTheCollection()
    {
        var result = RequestedCollections.TryCreate(
            collectionIds: ["sentinel-1"],
            allowedCollections: CollectionFixtureConfiguration.LoadAllowedCollections());

        var collections = Assert.IsType<RequestedCollections>(result.Value);
        Assert.True(result.IsValid);
        Assert.Null(result.Error);
        Assert.Equal(["sentinel-1"], collections.Values);
    }

    [Fact]
    public void TryCreate_WhenBothFixtureCollectionsAreRequestedInReverseOrder_CanonicalisesThem()
    {
        var result = RequestedCollections.TryCreate(
            collectionIds: ["sentinel-2", "sentinel-1"],
            allowedCollections: CollectionFixtureConfiguration.LoadAllowedCollections());

        var collections = Assert.IsType<RequestedCollections>(result.Value);
        Assert.True(result.IsValid);
        Assert.Null(result.Error);
        Assert.Equal(["sentinel-1", "sentinel-2"], collections.Values);
    }

    [Fact]
    public void TryCreate_WhenAnUnsupportedCollectionIsRequested_ReturnsCollectionsFieldError()
    {
        var result = RequestedCollections.TryCreate(
            collectionIds: ["sentinel-3"],
            allowedCollections: CollectionFixtureConfiguration.LoadAllowedCollections());

        AssertInvalid(result, "collection_not_supported");
    }

    [Fact]
    public void TryCreate_WhenACollectionIsRequestedTwice_ReturnsCollectionsFieldError()
    {
        var result = RequestedCollections.TryCreate(
            collectionIds: ["sentinel-1", "sentinel-1"],
            allowedCollections: CollectionFixtureConfiguration.LoadAllowedCollections());

        AssertInvalid(result, "collection_duplicate");
    }

    [Fact]
    public void TryCreate_WhenCallerMutatesSourceCollections_AcceptedCollectionsDoNotChange()
    {
        var sourceCollections = new List<string> { "sentinel-1" };
        var result = RequestedCollections.TryCreate(
            collectionIds: sourceCollections,
            allowedCollections: CollectionFixtureConfiguration.LoadAllowedCollections());

        sourceCollections[0] = "sentinel-2";

        var collections = Assert.IsType<RequestedCollections>(result.Value);
        Assert.Equal(["sentinel-1"], collections.Values);
    }

    [Theory]
    [MemberData(nameof(InvalidAllowedCollectionConfigurations))]
    public void AllowedCollections_WhenConfigurationIsInvalid_RejectsIt(string[] collectionIds)
    {
        Assert.Throws<ArgumentException>(() => new AllowedCollections(collectionIds));
    }

    public static IEnumerable<object[]> InvalidAllowedCollectionConfigurations()
    {
        yield return new object[] { Array.Empty<string>() };
        yield return new object[] { new[] { "sentinel-1", "sentinel-1" } };
        yield return new object[] { new[] { "sentinel-3" } };
    }

    private static void AssertInvalid(RequestedCollectionsCreationResult result, string expectedCode)
    {
        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        var error = Assert.IsType<RequestedCollectionsValidationError>(result.Error);
        Assert.Equal("collections", error.Field);
        Assert.Equal(expectedCode, error.Code);
    }
}
