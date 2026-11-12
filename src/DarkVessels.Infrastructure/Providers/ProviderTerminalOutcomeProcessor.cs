using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Operations;

namespace DarkVessels.Infrastructure.Providers;

/// <summary>
/// Applies only terminal, non-success provider outcomes to an already-active
/// live investigation. It is deliberately not registered in application
/// composition: live success needs a separate preview-storage and presentation
/// boundary before it can become a persisted result.
/// </summary>
public sealed class ProviderTerminalOutcomeProcessor
{
    private const string LiveSourceMode = "live";
    private const string NoDataSafeMessageCode = "no_matching_renderable_result";
    private readonly IInvestigationDataProvider _provider;
    private readonly ISafeOperationalDiagnosticRecorder _diagnosticRecorder;
    private readonly TimeProvider _timeProvider;

    public ProviderTerminalOutcomeProcessor(
        IInvestigationDataProvider provider,
        ISafeOperationalDiagnosticRecorder diagnosticRecorder,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(diagnosticRecorder);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _provider = provider;
        _diagnosticRecorder = diagnosticRecorder;
        _timeProvider = timeProvider;
    }

    public async Task<bool> ProcessAsync(
        Investigation investigation,
        ProviderAcquisitionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(investigation);
        ArgumentNullException.ThrowIfNull(request);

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

        var outcome = await _provider.AcquireAsync(request, cancellationToken);

        switch (outcome)
        {
            case ProviderAcquisitionNoData:
                investigation.MarkNoData(_timeProvider, NoDataSafeMessageCode);
                return true;

            case ProviderAcquisitionFailure failure:
                _diagnosticRecorder.RecordFailure(
                    investigation,
                    _timeProvider,
                    new RawDiagnosticInput(failure.Kind, string.Empty, string.Empty));
                return true;

            case ProviderAcquisitionSucceeded:
                throw new NotSupportedException(
                    "A live provider success requires the separate preview-storage and presentation boundary.");

            default:
                throw new InvalidOperationException("The provider returned an unsupported acquisition outcome.");
        }
    }

    private static bool IsTerminal(InvestigationState state) =>
        state is InvestigationState.Succeeded or InvestigationState.NoData or InvestigationState.Failed;
}
