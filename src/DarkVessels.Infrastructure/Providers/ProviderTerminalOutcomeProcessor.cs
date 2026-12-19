using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Selections;
using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Persistence;

namespace DarkVessels.Infrastructure.Providers;

/// <summary>
/// Applies a bounded provider outcome to an already-active live investigation.
/// The Worker loads the immutable offer and saves the tracked outcome.
/// </summary>
public sealed class ProviderTerminalOutcomeProcessor
{
    private const string LiveSourceMode = "live";
    private const string NoDataSafeMessageCode = "no_matching_renderable_result";
    private const string PreviewContentType = "image/png";
    private const string ResultIdPrefix = "cdse-preview-";
    private const string PreviewReferencePrefix = "preview://v1/";
    private const string PreviewReferenceSuffix = ".png";
    private const int OpaqueTokenLength = 64;
    private const int MaximumSourceIdentifierLength = 256;
    private readonly IInvestigationDataProvider _provider;
    private readonly ISafeOperationalDiagnosticRecorder _diagnosticRecorder;
    private readonly TimeProvider _timeProvider;
    private readonly ProviderRequestBounds _bounds;
    private readonly ProviderRetryPolicy? _retryPolicy;
    private readonly LiveCollections _collections;

    public ProviderTerminalOutcomeProcessor(
        IInvestigationDataProvider provider,
        ISafeOperationalDiagnosticRecorder diagnosticRecorder,
        TimeProvider timeProvider,
        ProviderRequestBounds bounds,
        ProviderRetryPolicy? retryPolicy = null,
        LiveCollections? collections = null)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(diagnosticRecorder);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(bounds);

        _provider = provider;
        _diagnosticRecorder = diagnosticRecorder;
        _timeProvider = timeProvider;
        _bounds = bounds;
        _retryPolicy = retryPolicy;
        _collections = collections ?? new LiveCollections(false);
    }

    public async Task<bool> ProcessAsync(
        PurchaseOrder order,
        PersistedDataSelection selection,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(selection);

        var investigation = order.Investigation ??
            throw new InvalidOperationException("The purchase order must include its investigation.");
        var selectedOffer = order.SelectedOffer ??
            throw new InvalidOperationException("The purchase order must include its selected offer.");

        if (IsTerminal(investigation.State))
        {
            return false;
        }

        if (!string.Equals(investigation.SourceMode, LiveSourceMode, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Only live investigations can use the provider outcome bridge.");
        }

        if (investigation.State != InvestigationState.Acquiring)
        {
            throw new InvalidOperationException("Only acquiring investigations can receive a provider outcome.");
        }

        if (!TryCreateTrustedRequest(order, selection, out var request))
        {
            throw new InvalidOperationException(
                "The live provider context must match one persisted order and selection.");
        }

        if (!_collections.Allows(selectedOffer.Collection))
        {
            _diagnosticRecorder.RecordFailure(investigation, _timeProvider,
                new RawDiagnosticInput(DiagnosticKind.RequestRejected, string.Empty, string.Empty));
            return true;
        }

        var acquisitionStarted = _timeProvider.GetTimestamp();
        var outcome = await _provider.AcquireAsync(request!, cancellationToken);
        var acquisitionDuration = TryGetElapsed(acquisitionStarted);

        switch (outcome)
        {
            case ProviderAcquisitionNoData:
                investigation.MarkNoData(_timeProvider, NoDataSafeMessageCode);
                RecordPerformanceEvidence(investigation, request!.Bounds, acquisitionDuration);
                return true;

            case ProviderAcquisitionFailure failure when selectedOffer.Collection == "sentinel-1" && TryScheduleRetry(investigation, failure.Kind):
                return true;

            case ProviderAcquisitionFailure failure:
                _diagnosticRecorder.RecordFailure(
                    investigation,
                    _timeProvider,
                    new RawDiagnosticInput(failure.Kind, string.Empty, string.Empty));
                RecordPerformanceEvidence(investigation, request!.Bounds, acquisitionDuration);
                return true;

            case ProviderAcquisitionSucceeded success when !IsValidSuccess(success, selectedOffer, request!.Bounds):
                _diagnosticRecorder.RecordFailure(
                    investigation,
                    _timeProvider,
                    new RawDiagnosticInput(DiagnosticKind.MalformedResponse, string.Empty, string.Empty));
                RecordPerformanceEvidence(investigation, request!.Bounds, acquisitionDuration);
                return true;

            case ProviderAcquisitionSucceeded success:
                investigation.StartProcessing(_timeProvider);
                investigation.CompleteSucceeded(
                    _timeProvider,
                    InvestigationResult.CreateLive(
                        resultId: success.ResultId,
                        sourceIdentifier: selectedOffer.SourceIdentifier,
                        acquiredAtUtc: selectedOffer.AcquiredAtUtc,
                        previewReference: success.PreviewReference,
                        optical: selectedOffer.Collection == "sentinel-2"));
                RecordPerformanceEvidence(
                    investigation,
                    request!.Bounds,
                    acquisitionDuration,
                    success.PreviewByteCount);
                return true;

            default:
                throw new InvalidOperationException("The provider returned an unsupported acquisition outcome.");
        }
    }

    private static bool IsTerminal(InvestigationState state) =>
        state is InvestigationState.Succeeded or InvestigationState.NoData or InvestigationState.Failed;

    private void RecordPerformanceEvidence(
        Investigation investigation,
        ProviderRequestBounds bounds,
        TimeSpan? acquisitionDuration,
        long? producedByteCount = null)
    {
        ArgumentNullException.ThrowIfNull(investigation);
        ArgumentNullException.ThrowIfNull(bounds);

        investigation.RecordPerformanceEvidence(InvestigationPerformanceEvidence.Create(new()
        {
            AcquisitionDuration = acquisitionDuration,
            TotalJobDuration = TryGetLifecycleDuration(
                investigation.AcquiringAtUtc,
                investigation.TerminalAtUtc),
            QueueAge = investigation.TryGetQueueAge(),
            RetryCount = investigation.RetryCount,
            TransferredOrProducedByteCount = producedByteCount,
            MaximumPreviewWidthPixels = bounds.MaximumPreviewWidthPixels,
            MaximumPreviewHeightPixels = bounds.MaximumPreviewHeightPixels,
            MaximumPreviewBytes = bounds.MaximumPreviewBytes,
            AcquisitionTimeout = bounds.AcquisitionTimeout
        }));
    }

    private TimeSpan? TryGetElapsed(long startedTimestamp)
    {
        var elapsed = _timeProvider.GetElapsedTime(startedTimestamp, _timeProvider.GetTimestamp());
        return elapsed < TimeSpan.Zero ? null : elapsed;
    }

    private bool TryScheduleRetry(Investigation investigation, DiagnosticKind kind)
    {
        if (_retryPolicy is not { } retryPolicy ||
            !retryPolicy.TryGetDelay(kind, investigation.RetryCount, out var retryDelay))
        {
            return false;
        }

        _diagnosticRecorder.RecordRetry(
            investigation,
            _timeProvider,
            new RawDiagnosticInput(kind, string.Empty, string.Empty),
            retryDelay);
        return true;
    }

    private static TimeSpan? TryGetLifecycleDuration(
        DateTimeOffset? acquiringAtUtc,
        DateTimeOffset? terminalAtUtc)
    {
        if (acquiringAtUtc is null || terminalAtUtc is null || terminalAtUtc < acquiringAtUtc)
        {
            return null;
        }

        return terminalAtUtc.Value - acquiringAtUtc.Value;
    }

    private bool TryCreateTrustedRequest(
        PurchaseOrder order,
        PersistedDataSelection selection,
        out ProviderAcquisitionRequest? request)
    {
        request = null;
        var investigation = order.Investigation;
        var selectedOffer = order.SelectedOffer;

        if (investigation is null ||
            selectedOffer is null ||
            order.Id == Guid.Empty ||
            investigation.PurchaseOrderId != order.Id ||
            selection.Id == Guid.Empty ||
            order.SelectionId != selection.Id ||
            !string.Equals(order.OrganisationId, selection.OrganisationId, StringComparison.Ordinal) ||
            !string.Equals(investigation.SourceMode, LiveSourceMode, StringComparison.Ordinal) ||
            !string.Equals(selectedOffer.SourceMode, LiveSourceMode, StringComparison.Ordinal) ||
            !string.Equals(selection.SourceMode, LiveSourceMode, StringComparison.Ordinal) ||
            selectedOffer.FixtureOutcomeId is not null ||
            selectedOffer.Collection is not ("sentinel-1" or "sentinel-2") ||
            selection.RequestedCollections is not [var requestedCollection] ||
            !string.Equals(requestedCollection, selectedOffer.Collection, StringComparison.Ordinal) ||
            !IsSafeSourceIdentifier(selectedOffer.SourceIdentifier) ||
            selectedOffer.AcquiredAtUtc.Offset != TimeSpan.Zero ||
            DateOnly.FromDateTime(selectedOffer.AcquiredAtUtc.UtcDateTime) < selection.StartDate ||
            DateOnly.FromDateTime(selectedOffer.AcquiredAtUtc.UtcDateTime) > selection.EndDate ||
            !TryCreateDateRange(selection, out var dateRange) ||
            !TryCreateAreaOfInterest(selection, out var areaOfInterest))
        {
            return false;
        }

        try
        {
            request = new ProviderAcquisitionRequest(
                new ProviderOffer(
                    selectedOffer.OfferId,
                    selectedOffer.Collection,
                    selectedOffer.SourceIdentifier,
                    selectedOffer.AcquiredAtUtc,
                    selectedOffer.SpatialContext,
                    selectedOffer.TileCloudPercent),
                areaOfInterest!,
                dateRange!,
                _bounds);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    internal static bool TryCreateDateRange(
        PersistedDataSelection selection,
        out DateRange? dateRange)
    {
        var result = DateRange.TryCreate(
            selection.StartDate,
            selection.EndDate,
            new DateRangeLimit(maximumInclusiveDays: 31));
        dateRange = result.Value;
        return result.IsValid;
    }

    internal static bool TryCreateAreaOfInterest(
        PersistedDataSelection selection,
        out Wgs84PolygonInput? areaOfInterest)
    {
        areaOfInterest = null;
        var polygon = selection.AreaOfInterest;
        if (polygon is null ||
            polygon.SRID != 4326 ||
            polygon.IsEmpty ||
            !polygon.IsValid ||
            polygon.NumInteriorRings != 0)
        {
            return false;
        }

        var result = Wgs84PolygonInput.TryCreate(
            polygon.ExteriorRing.Coordinates
                .Select(coordinate => new Wgs84Position(coordinate.X, coordinate.Y))
                .ToArray());
        areaOfInterest = result.Value;
        return result.IsValid;
    }

    private static bool IsValidSuccess(
        ProviderAcquisitionSucceeded success,
        SelectedOfferSnapshot selectedOffer,
        ProviderRequestBounds bounds) =>
        IsOpaqueValue(success.ResultId, ResultIdPrefix, suffix: string.Empty) &&
        string.Equals(
            success.SourceIdentifier,
            selectedOffer.SourceIdentifier,
            StringComparison.Ordinal) &&
        success.AcquiredAtUtc.Offset == TimeSpan.Zero &&
        success.AcquiredAtUtc.EqualsExact(selectedOffer.AcquiredAtUtc) &&
        IsOpaqueValue(success.PreviewReference, PreviewReferencePrefix, PreviewReferenceSuffix) &&
        string.Equals(success.ContentType, PreviewContentType, StringComparison.Ordinal) &&
        success.PreviewByteCount > 0 &&
        success.PreviewByteCount <= bounds.MaximumPreviewBytes &&
        string.Equals(
            success.ProcessingSummary,
            ProviderAcquisitionSucceeded.SummaryFor(selectedOffer.Collection),
            StringComparison.Ordinal);

    private static bool IsOpaqueValue(string? value, string prefix, string suffix)
    {
        if (value is null ||
            value.Length != prefix.Length + OpaqueTokenLength + suffix.Length ||
            !value.StartsWith(prefix, StringComparison.Ordinal) ||
            !value.EndsWith(suffix, StringComparison.Ordinal))
        {
            return false;
        }

        var token = value.AsSpan(prefix.Length, OpaqueTokenLength);
        foreach (var character in token)
        {
            if (!char.IsAsciiDigit(character) && character is not (>= 'a' and <= 'f'))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsSafeSourceIdentifier(string? sourceIdentifier) =>
        !string.IsNullOrWhiteSpace(sourceIdentifier) &&
        sourceIdentifier.Length <= MaximumSourceIdentifierLength &&
        sourceIdentifier.All(character =>
            char.IsAsciiLetterOrDigit(character) || character is '_' or '-' or '.');
}
