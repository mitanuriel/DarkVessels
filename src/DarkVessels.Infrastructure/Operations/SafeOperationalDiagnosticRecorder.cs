using DarkVessels.Domain.Investigations;
using Microsoft.Extensions.Logging;

namespace DarkVessels.Infrastructure.Operations;

/// <summary>
/// Closed, server-side classifications for a transient diagnostic. Callers
/// cannot supply a category or public message code directly.
/// </summary>
public enum DiagnosticKind
{
    ProviderUnavailable,
    RequestRejected,
    RequestTimedOut,
    AuthenticationOrConfiguration,
    RateLimited,
    MalformedResponse
}

/// <summary>
/// Transient input at the diagnostic boundary. Its raw fields may contain
/// sensitive information and must be dropped rather than sanitised, persisted,
/// returned, or logged.
/// </summary>
public sealed record RawDiagnosticInput(
    DiagnosticKind Kind,
    string RawPayload,
    string RawConfiguration);

/// <summary>
/// The only diagnostic shape allowed to leave the redaction boundary.
/// </summary>
public sealed record SafeOperationalDiagnostic(
    string FailureCategory,
    string SafeMessageCode,
    string SafeMessageText);

public interface ISafeOperationalDiagnosticRecorder
{
    SafeOperationalDiagnostic RecordFailure(
        Investigation investigation,
        TimeProvider timeProvider,
        RawDiagnosticInput rawDiagnostic);

    SafeOperationalDiagnostic RecordRetry(
        Investigation investigation,
        TimeProvider timeProvider,
        RawDiagnosticInput rawDiagnostic,
        TimeSpan retryDelay);
}

/// <summary>
/// Drops raw diagnostic/configuration text and records only allow-listed safe
/// fields. The logger receives no exception object or raw input.
/// </summary>
public sealed class SafeOperationalDiagnosticRecorder(
    ISafeMessageCatalog safeMessageCatalog,
    ILogger<SafeOperationalDiagnosticRecorder> logger) : ISafeOperationalDiagnosticRecorder
{
    public SafeOperationalDiagnostic RecordFailure(
        Investigation investigation,
        TimeProvider timeProvider,
        RawDiagnosticInput rawDiagnostic)
    {
        ArgumentNullException.ThrowIfNull(investigation);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(rawDiagnostic);

        var diagnostic = CreateSafeDiagnostic(rawDiagnostic);

        investigation.MarkFailed(
            timeProvider,
            diagnostic.FailureCategory,
            diagnostic.SafeMessageCode);
        logger.LogWarning(
            "Investigation {CorrelationId} recorded safe diagnostic category {FailureCategory}, code {SafeMessageCode}, and message {SafeMessageText}.",
            investigation.CorrelationId,
            diagnostic.FailureCategory,
            diagnostic.SafeMessageCode,
            diagnostic.SafeMessageText);

        return diagnostic;
    }

    public SafeOperationalDiagnostic RecordRetry(
        Investigation investigation,
        TimeProvider timeProvider,
        RawDiagnosticInput rawDiagnostic,
        TimeSpan retryDelay)
    {
        ArgumentNullException.ThrowIfNull(investigation);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(rawDiagnostic);

        var diagnostic = CreateSafeDiagnostic(rawDiagnostic);
        investigation.ScheduleRetry(
            timeProvider,
            diagnostic.FailureCategory,
            diagnostic.SafeMessageCode,
            retryDelay);
        logger.LogWarning(
            "Investigation {CorrelationId} scheduled retry {RetryCount} after safe diagnostic category {FailureCategory} and code {SafeMessageCode}.",
            investigation.CorrelationId,
            investigation.RetryCount,
            diagnostic.FailureCategory,
            diagnostic.SafeMessageCode);

        return diagnostic;
    }

    private SafeOperationalDiagnostic CreateSafeDiagnostic(RawDiagnosticInput rawDiagnostic)
    {
        var definition = SafeDiagnosticDefinitions.FromKind(rawDiagnostic.Kind);
        var safeMessage = safeMessageCatalog.ResolveUntrusted(definition.SafeMessageCode);
        return new SafeOperationalDiagnostic(
            definition.FailureCategory,
            safeMessage.Code,
            safeMessage.Text);
    }
}

internal sealed record SafeDiagnosticDefinition(
    string FailureCategory,
    string SafeMessageCode);

internal static class SafeDiagnosticDefinitions
{
    private static readonly SafeDiagnosticDefinition GenericFallback = new(
        "unclassified",
        "diagnostic_details_unavailable");
    private static readonly SafeDiagnosticDefinition ProviderUnavailable = new(
        "provider_unavailable",
        "source_temporarily_unavailable");
    private static readonly SafeDiagnosticDefinition RequestRejected = new(
        "request_rejected",
        "source_rejected_request");
    private static readonly SafeDiagnosticDefinition RequestTimedOut = new(
        "timeout",
        "source_request_timed_out");
    private static readonly SafeDiagnosticDefinition AuthenticationOrConfiguration = new(
        "authentication_or_configuration",
        "live_source_not_configured");
    private static readonly SafeDiagnosticDefinition RateLimited = new(
        "rate_limited",
        "source_rate_limited");
    private static readonly SafeDiagnosticDefinition MalformedResponse = new(
        "malformed_response",
        "source_response_invalid");
    private static readonly IReadOnlyDictionary<DiagnosticKind, SafeDiagnosticDefinition> ByKind =
        new Dictionary<DiagnosticKind, SafeDiagnosticDefinition>
        {
            [DiagnosticKind.ProviderUnavailable] = ProviderUnavailable,
            [DiagnosticKind.RequestRejected] = RequestRejected,
            [DiagnosticKind.RequestTimedOut] = RequestTimedOut,
            [DiagnosticKind.AuthenticationOrConfiguration] = AuthenticationOrConfiguration,
            [DiagnosticKind.RateLimited] = RateLimited,
            [DiagnosticKind.MalformedResponse] = MalformedResponse
        };
    private static readonly IReadOnlyDictionary<string, SafeDiagnosticDefinition> BySafeMessageCode =
        ByKind.Values.ToDictionary(definition => definition.SafeMessageCode, StringComparer.Ordinal);

    internal static SafeDiagnosticDefinition FromKind(DiagnosticKind kind) =>
        ByKind.TryGetValue(kind, out var definition) ? definition : GenericFallback;

    internal static SafeDiagnosticDefinition FromPersistedSafeMessageCode(string? safeMessageCode) =>
        safeMessageCode is not null && BySafeMessageCode.TryGetValue(safeMessageCode, out var definition)
            ? definition
            : GenericFallback;
}
