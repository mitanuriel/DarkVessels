using System.Diagnostics;
using DarkVessels.Domain.Selections;
using DarkVessels.Infrastructure.Providers;
using DarkVessels.Worker;
using Microsoft.Extensions.Configuration;
using Xunit.Abstractions;

namespace DarkVessels.Infrastructure.IntegrationTests.Providers;

public sealed class CopernicusLiveCatalogTests(ITestOutputHelper output)
{
    [LiveCopernicusFact]
    [Trait("Category", "LiveCopernicus")]
    public async Task NamedBoundedSentinelOneRequest_ReturnsSanitisedCatalogMetadata()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(typeof(WorkerComposition).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();
        var sourceMode = configuration["SourcePolicy:Mode"];
        var liveEnabled = bool.TryParse(configuration["SourcePolicy:LiveEnabled"], out var configuredLiveEnabled) &&
            configuredLiveEnabled;
        var clientId = configuration["Copernicus:ClientId"];
        var clientSecret = configuration["Copernicus:ClientSecret"];

        Assert.True(
            string.Equals(sourceMode, "Live", StringComparison.OrdinalIgnoreCase),
            "The live check requires SourcePolicy__Mode=Live.");
        Assert.True(liveEnabled, "The live check requires SourcePolicy__LiveEnabled=true.");
        Assert.True(
            CopernicusCredentialPresence.IsComplete(clientId, clientSecret),
            "The live check requires Copernicus:ClientId and Copernicus:ClientSecret in the Worker User Secrets store or environment.");

        var policy = LiveProviderPolicy.Create(sourceMode, liveEnabled, credentialsAvailable: true);
        Assert.True(policy.CanContactProvider);

        using var httpClient = new HttpClient(new HttpClientHandler
        {
            AllowAutoRedirect = false
        })
        {
            Timeout = Timeout.InfiniteTimeSpan
        };
        var provider = new GuardedLiveDataProvider(
            policy,
            () => new CopernicusDataProvider(
                httpClient,
                clientId!,
                clientSecret!,
                TimeProvider.System));
        var stopwatch = Stopwatch.StartNew();

        var outcome = await provider.FindOffersAsync(CreateNamedRequest());

        stopwatch.Stop();
        var found = Assert.IsType<ProviderOffersFound>(outcome);
        var offer = Assert.Single(found.Offers);
        Assert.StartsWith("cdse-s1-", offer.OfferId, StringComparison.Ordinal);
        Assert.Equal("sentinel-1", offer.Collection);
        Assert.False(string.IsNullOrWhiteSpace(offer.SourceIdentifier));
        Assert.Equal(TimeSpan.Zero, offer.AcquiredAtUtc.Offset);
        Assert.InRange(offer.AcquiredAtUtc, DateRangeStart, DateRangeEnd);
        Assert.True(offer.SpatialContext.MinimumLongitude < offer.SpatialContext.MaximumLongitude);
        Assert.True(offer.SpatialContext.MinimumLatitude < offer.SpatialContext.MaximumLatitude);
        output.WriteLine(
            "Bounded Sentinel-1 catalogue check returned one sanitised offer in {0} ms.",
            stopwatch.ElapsedMilliseconds);
    }

    private static readonly DateTimeOffset DateRangeStart =
        new(2024, 9, 9, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset DateRangeEnd =
        new DateTimeOffset(2024, 10, 9, 23, 59, 59, TimeSpan.Zero)
            .AddTicks(TimeSpan.TicksPerSecond - 1);

    private static ProviderOfferSearchRequest CreateNamedRequest()
    {
        var area = Wgs84PolygonInput.TryCreate(
        [
            new Wgs84Position(10, 56),
            new Wgs84Position(10.01, 56),
            new Wgs84Position(10.01, 56.01),
            new Wgs84Position(10, 56.01),
            new Wgs84Position(10, 56)
        ]).Value ?? throw new InvalidOperationException("The named live AOI must remain structurally valid.");
        var dateRange = DateRange.TryCreate(
            new DateOnly(2024, 9, 9),
            new DateOnly(2024, 10, 9),
            new DateRangeLimit(31)).Value ??
            throw new InvalidOperationException("The named live date range must remain valid.");

        return new ProviderOfferSearchRequest(
            area,
            dateRange,
            "sentinel-1",
            new ProviderRequestBounds(
                maximumOffersPerSelection: 1,
                offerSearchTimeout: TimeSpan.FromSeconds(20),
                acquisitionTimeout: TimeSpan.FromSeconds(90),
                maximumPreviewWidthPixels: 1024,
                maximumPreviewHeightPixels: 1024,
                maximumPreviewBytes: 2 * 1024 * 1024));
    }
}

public sealed class LiveCopernicusFactAttribute : FactAttribute
{
    public LiveCopernicusFactAttribute()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable("RUN_LIVE_COPERNICUS_TESTS"),
                "true",
                StringComparison.OrdinalIgnoreCase))
        {
            Skip = "Set RUN_LIVE_COPERNICUS_TESTS=true to run the explicit live CDSE check.";
        }
    }
}
