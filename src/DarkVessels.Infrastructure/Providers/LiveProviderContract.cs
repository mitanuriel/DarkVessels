using DarkVessels.Domain.Offers;
using DarkVessels.Domain.Selections;
using DarkVessels.Infrastructure.Operations;

namespace DarkVessels.Infrastructure.Providers;

/// <summary>
/// The only states in which a future live provider may be considered. The
/// policy deliberately carries no credential value; composition will supply
/// only a boolean indicating whether server-side credentials are complete.
/// </summary>
public enum LiveProviderAvailability
{
    Disabled,
    NotConfigured,
    Enabled
}

/// <summary>
/// Fail-closed gate for the future live-provider adapter. Fixture, unknown,
/// disabled, and incomplete configurations cannot construct or contact it.
/// </summary>
public sealed class LiveProviderPolicy
{
    private const string LiveMode = "live";

    private LiveProviderPolicy(LiveProviderAvailability availability)
    {
        Availability = availability;
    }

    public LiveProviderAvailability Availability { get; }

    public bool CanContactProvider => Availability == LiveProviderAvailability.Enabled;

    public static LiveProviderPolicy Create(
        string? configuredSourceMode,
        bool liveEnabled,
        bool credentialsAvailable)
    {
        if (!string.Equals(configuredSourceMode, LiveMode, StringComparison.OrdinalIgnoreCase) ||
            !liveEnabled)
        {
            return new LiveProviderPolicy(LiveProviderAvailability.Disabled);
        }

        return new LiveProviderPolicy(
            credentialsAvailable
                ? LiveProviderAvailability.Enabled
                : LiveProviderAvailability.NotConfigured);
    }
}

/// <summary>
/// The bounded, provider-neutral operations required by the future worker.
/// Implementations must return only typed success, no-data, or closed failure
/// outcomes; they must not return raw HTTP, credential, payload, or exception
/// data through this contract.
/// </summary>
public interface IInvestigationDataProvider
{
    Task<ProviderOfferSearchOutcome> FindOffersAsync(
        ProviderOfferSearchRequest request,
        CancellationToken cancellationToken = default);

    Task<ProviderAcquisitionOutcome> AcquireAsync(
        ProviderAcquisitionRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Effective limits copied into an outbound live request. They make an
/// unbounded catalogue or preview request impossible at the adapter boundary.
/// </summary>
public sealed class ProviderRequestBounds
{
    private const int MaximumOffers = 5;
    private const int MaximumPreviewDimensionPixels = 1024;
    private const long MaximumPreviewSizeBytes = 2 * 1024 * 1024;
    private static readonly TimeSpan MaximumOfferSearchDuration = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan MaximumAcquisitionDuration = TimeSpan.FromSeconds(90);

    public ProviderRequestBounds(
        int maximumOffersPerSelection,
        TimeSpan offerSearchTimeout,
        TimeSpan acquisitionTimeout,
        int maximumPreviewWidthPixels,
        int maximumPreviewHeightPixels,
        long maximumPreviewBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumOffersPerSelection);
        EnsurePositive(offerSearchTimeout, nameof(offerSearchTimeout));
        EnsurePositive(acquisitionTimeout, nameof(acquisitionTimeout));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPreviewWidthPixels);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPreviewHeightPixels);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPreviewBytes);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maximumOffersPerSelection, MaximumOffers);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(offerSearchTimeout, MaximumOfferSearchDuration);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(acquisitionTimeout, MaximumAcquisitionDuration);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maximumPreviewWidthPixels, MaximumPreviewDimensionPixels);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maximumPreviewHeightPixels, MaximumPreviewDimensionPixels);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maximumPreviewBytes, MaximumPreviewSizeBytes);

        MaximumOffersPerSelection = maximumOffersPerSelection;
        OfferSearchTimeout = offerSearchTimeout;
        AcquisitionTimeout = acquisitionTimeout;
        MaximumPreviewWidthPixels = maximumPreviewWidthPixels;
        MaximumPreviewHeightPixels = maximumPreviewHeightPixels;
        MaximumPreviewBytes = maximumPreviewBytes;
    }

    public int MaximumOffersPerSelection { get; }

    public TimeSpan OfferSearchTimeout { get; }

    public TimeSpan AcquisitionTimeout { get; }

    public int MaximumPreviewWidthPixels { get; }

    public int MaximumPreviewHeightPixels { get; }

    public long MaximumPreviewBytes { get; }

    private static void EnsurePositive(TimeSpan value, string parameterName)
    {
        if (value <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(parameterName, "The configured timeout must be positive.");
        }
    }
}

/// <summary>
/// One bounded live collection per server-authorised search.
/// </summary>
public sealed class ProviderOfferSearchRequest
{
    public ProviderOfferSearchRequest(
        Wgs84PolygonInput areaOfInterest,
        DateRange dateRange,
        string collection,
        ProviderRequestBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(areaOfInterest);
        ArgumentNullException.ThrowIfNull(dateRange);
        RequireSupportedCollection(collection);
        ArgumentNullException.ThrowIfNull(bounds);

        AreaOfInterest = areaOfInterest;
        DateRange = dateRange;
        Collection = collection;
        Bounds = bounds;
    }

    public Wgs84PolygonInput AreaOfInterest { get; }

    public DateRange DateRange { get; }

    public string Collection { get; }

    public ProviderRequestBounds Bounds { get; }

    internal static void RequireSupportedCollection(string collection)
    {
        if (collection is not ("sentinel-1" or "sentinel-2"))
        {
            throw new ArgumentException(
                "Unsupported Sentinel collection.",
                nameof(collection));
        }
    }
}

/// <summary>
/// A server-trusted catalogue offer. It has no browser input, payment state,
/// fixture outcome, raw provider payload, or credential-bearing URL.
/// </summary>
public sealed class ProviderOffer
{
    public ProviderOffer(
        string offerId,
        string collection,
        string sourceIdentifier,
        DateTimeOffset acquiredAtUtc,
        OfferSpatialContext spatialContext,
        double? tileCloudPercent = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(offerId);
        ProviderOfferSearchRequest.RequireSupportedCollection(collection);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceIdentifier);
        ArgumentNullException.ThrowIfNull(spatialContext);

        if (acquiredAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Provider acquisition timestamps must be UTC.", nameof(acquiredAtUtc));
        }

        OfferId = offerId;
        Collection = collection;
        SourceIdentifier = sourceIdentifier;
        AcquiredAtUtc = acquiredAtUtc;
        SpatialContext = spatialContext;
        if (tileCloudPercent is double cloud &&
            (collection != "sentinel-2" || !double.IsFinite(cloud) || cloud is < 0 or > 100))
        {
            throw new ArgumentOutOfRangeException(nameof(tileCloudPercent));
        }
        TileCloudPercent = tileCloudPercent;
    }

    public string OfferId { get; }

    public string Collection { get; }

    public string SourceIdentifier { get; }

    public DateTimeOffset AcquiredAtUtc { get; }

    public OfferSpatialContext SpatialContext { get; }

    public double? TileCloudPercent { get; }
}

/// <summary>
/// The trusted live input for a clipped/rendered preview acquisition. It keeps
/// the selected offer, original bounded AOI, date range, and effective limits
/// together so a later adapter cannot request a global product.
/// </summary>
public sealed class ProviderAcquisitionRequest
{
    public ProviderAcquisitionRequest(
        ProviderOffer offer,
        Wgs84PolygonInput areaOfInterest,
        DateRange dateRange,
        ProviderRequestBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentNullException.ThrowIfNull(areaOfInterest);
        ArgumentNullException.ThrowIfNull(dateRange);
        ArgumentNullException.ThrowIfNull(bounds);

        Offer = offer;
        AreaOfInterest = areaOfInterest;
        DateRange = dateRange;
        Bounds = bounds;
    }

    public ProviderOffer Offer { get; }

    public Wgs84PolygonInput AreaOfInterest { get; }

    public DateRange DateRange { get; }

    public ProviderRequestBounds Bounds { get; }
}

public abstract record ProviderOfferSearchOutcome;

public sealed record ProviderOffersFound(IReadOnlyList<ProviderOffer> Offers) : ProviderOfferSearchOutcome;

public sealed record ProviderNoOffers : ProviderOfferSearchOutcome;

public sealed record ProviderOfferSearchFailure(DiagnosticKind Kind) : ProviderOfferSearchOutcome;

public abstract record ProviderAcquisitionOutcome;

/// <summary>
/// Describes a completed preview without carrying preview bytes through this
/// contract. An adapter-side storage boundary validates the content and creates
/// the opaque application reference; presentation remains a separate concern.
/// </summary>
public sealed record ProviderAcquisitionSucceeded(
    string ResultId,
    string SourceIdentifier,
    DateTimeOffset AcquiredAtUtc,
    string PreviewReference,
    string ContentType,
    long PreviewByteCount,
    string ProcessingSummary) : ProviderAcquisitionOutcome
{
    public static string SummaryFor(string collection) => collection == "sentinel-2"
        ? DarkVessels.Domain.Investigations.InvestigationResult.SafeOpticalProcessingSummary
        : SafeSentinelOneProcessingSummary;

    public const string SafeSentinelOneProcessingSummary =
        DarkVessels.Domain.Investigations.InvestigationResult.SafeLiveProcessingSummary;
}

public sealed record ProviderAcquisitionNoData : ProviderAcquisitionOutcome;

public sealed record ProviderAcquisitionFailure(DiagnosticKind Kind) : ProviderAcquisitionOutcome;

/// <summary>
/// Lazily constructs a provider only after the explicitly enabled policy has
/// been evaluated. Any other state fails before provider construction or I/O.
/// </summary>
public sealed class GuardedLiveDataProvider : IInvestigationDataProvider
{
    private readonly LiveProviderPolicy _policy;
    private readonly Lazy<IInvestigationDataProvider> _provider;

    public GuardedLiveDataProvider(
        LiveProviderPolicy policy,
        Func<IInvestigationDataProvider> providerFactory)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(providerFactory);

        _policy = policy;
        _provider = new Lazy<IInvestigationDataProvider>(() =>
            providerFactory() ?? throw new InvalidOperationException("The live provider factory returned null."));
    }

    public Task<ProviderOfferSearchOutcome> FindOffersAsync(
        ProviderOfferSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _policy.CanContactProvider
            ? _provider.Value.FindOffersAsync(request, cancellationToken)
            : Task.FromResult<ProviderOfferSearchOutcome>(
                new ProviderOfferSearchFailure(DiagnosticKind.AuthenticationOrConfiguration));
    }

    public Task<ProviderAcquisitionOutcome> AcquireAsync(
        ProviderAcquisitionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _policy.CanContactProvider
            ? _provider.Value.AcquireAsync(request, cancellationToken)
            : Task.FromResult<ProviderAcquisitionOutcome>(
                new ProviderAcquisitionFailure(DiagnosticKind.AuthenticationOrConfiguration));
    }
}
