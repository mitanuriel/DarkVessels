using System.Diagnostics;
using DarkVessels.Domain.Selections;
using DarkVessels.Infrastructure.Providers;
using DarkVessels.Worker;
using Microsoft.Extensions.Configuration;
using Xunit.Abstractions;

namespace DarkVessels.Infrastructure.IntegrationTests.Providers;

public sealed class CopernicusLivePreviewTests(ITestOutputHelper output)
{
    [LiveCopernicusPreviewFact]
    [Trait("Category", "LiveCopernicusPreview")]
    public async Task NamedBoundedSentinelOneRequest_StoresValidatedRenderedPreview()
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
            "The live preview check requires SourcePolicy__Mode=Live.");
        Assert.True(liveEnabled, "The live preview check requires SourcePolicy__LiveEnabled=true.");
        Assert.True(
            CopernicusCredentialPresence.IsComplete(clientId, clientSecret),
            "The live preview check requires Copernicus:ClientId and Copernicus:ClientSecret in the Worker User Secrets store or environment.");

        var policy = LiveProviderPolicy.Create(sourceMode, liveEnabled, credentialsAvailable: true);
        Assert.True(policy.CanContactProvider);

        var storageRoot = Path.Combine(
            Path.GetTempPath(),
            $"darkvessels-cdse-preview-{Guid.NewGuid():N}");
        try
        {
            using var httpClient = new HttpClient(new HttpClientHandler
            {
                AllowAutoRedirect = false
            })
            {
                Timeout = Timeout.InfiniteTimeSpan
            };
            var previewStore = new FileSystemProviderPreviewStore(storageRoot);
            var provider = new GuardedLiveDataProvider(
                policy,
                () => new CopernicusDataProvider(
                    httpClient,
                    clientId!,
                    clientSecret!,
                    TimeProvider.System,
                    previewStore));
            var searchRequest = CreateNamedRequest();
            var stopwatch = Stopwatch.StartNew();

            var searchOutcome = await provider.FindOffersAsync(searchRequest);
            var offer = Assert.Single(Assert.IsType<ProviderOffersFound>(searchOutcome).Offers);
            var acquisitionOutcome = await provider.AcquireAsync(
                new ProviderAcquisitionRequest(
                    offer,
                    searchRequest.AreaOfInterest,
                    searchRequest.DateRange,
                    searchRequest.Bounds));

            stopwatch.Stop();
            var success = Assert.IsType<ProviderAcquisitionSucceeded>(acquisitionOutcome);
            Assert.True(
                string.Equals(offer.SourceIdentifier, success.SourceIdentifier, StringComparison.Ordinal),
                "The preview provenance did not match the selected catalogue offer.");
            Assert.True(
                offer.AcquiredAtUtc == success.AcquiredAtUtc,
                "The preview acquisition time did not match the selected catalogue offer.");
            Assert.True(
                success.PreviewReference.StartsWith("preview://v1/", StringComparison.Ordinal),
                "The preview reference did not use the opaque application scheme.");
            Assert.True(
                !success.PreviewReference.Contains(storageRoot, StringComparison.Ordinal),
                "The preview reference exposed its storage root.");
            Assert.True(
                !success.PreviewReference.Contains("file:", StringComparison.OrdinalIgnoreCase),
                "The preview reference exposed a filesystem URI.");
            Assert.Equal("image/png", success.ContentType);
            Assert.InRange(success.PreviewByteCount, 1, searchRequest.Bounds.MaximumPreviewBytes);
            Assert.Equal(
                "Rendered Sentinel-1 GRD preview. No vessel-detection analysis was performed.",
                success.ProcessingSummary);

            var preview = await previewStore.ReadAsync(
                success.PreviewReference,
                searchRequest.Bounds.MaximumPreviewBytes);
            Assert.NotNull(preview);
            Assert.Equal("image/png", preview.ContentType);
            Assert.Equal(256, preview.Width);
            Assert.Equal(256, preview.Height);
            Assert.Equal(success.PreviewByteCount, preview.Content.LongLength);

            var storedFiles = Directory.EnumerateFiles(storageRoot).ToArray();
            var storedFile = Assert.Single(storedFiles);
            Assert.True(
                storedFile.EndsWith(".png", StringComparison.Ordinal),
                "The stored preview did not use the expected PNG extension.");
            Assert.Empty(Directory.EnumerateFiles(storageRoot, "*.tmp"));
            output.WriteLine(
                "Bounded Sentinel-1 preview check stored a {0}x{1} PNG ({2} bytes) in {3} ms.",
                preview.Width,
                preview.Height,
                preview.Content.LongLength,
                stopwatch.ElapsedMilliseconds);
        }
        finally
        {
            if (Directory.Exists(storageRoot))
            {
                Directory.Delete(storageRoot, recursive: true);
            }
        }

        Assert.False(Directory.Exists(storageRoot));
    }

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
                maximumPreviewWidthPixels: 256,
                maximumPreviewHeightPixels: 256,
                maximumPreviewBytes: 2 * 1024 * 1024));
    }
}

public sealed class LiveCopernicusPreviewFactAttribute : FactAttribute
{
    public LiveCopernicusPreviewFactAttribute()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable("RUN_LIVE_COPERNICUS_PREVIEW_TESTS"),
                "true",
                StringComparison.OrdinalIgnoreCase))
        {
            Skip = "Set RUN_LIVE_COPERNICUS_PREVIEW_TESTS=true to run the explicit live CDSE preview check.";
        }
    }
}
