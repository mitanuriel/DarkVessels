using System.Text.Json;
using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Operations;
using Microsoft.Extensions.Logging;

namespace DarkVessels.Infrastructure.IntegrationTests.Operations;

public sealed class SafeOperationalDiagnosticRecorderTests
{
    private const string RedactionSentinel = "TEST_SECRET_SENTINEL_6F2B";

    [Fact]
    public void ResolveUntrusted_WhenKnownSafeCodeIsRequested_ReturnsOnlyTheAllowListedSafeMessage()
    {
        var catalog = FixtureSafeMessageCatalog.LoadEmbedded();

        var safeMessage = catalog.ResolveUntrusted("source_request_timed_out");

        Assert.Equal("source_request_timed_out", safeMessage.Code);
        Assert.Equal("The source request timed out.", safeMessage.Text);
        Assert.Equal(
            ["Code", "Text"],
            typeof(SafeMessage).GetProperties().Select(property => property.Name).Order());
        AssertSecretFree(JsonSerializer.Serialize(safeMessage));
    }

    [Fact]
    public void ResolveUntrusted_WhenCodeContainsSecretLikeText_ReturnsTheFixedFallbackWithoutEchoingInput()
    {
        var catalog = FixtureSafeMessageCatalog.LoadEmbedded();

        var safeMessage = catalog.ResolveUntrusted($"source-timeout-{RedactionSentinel}");

        Assert.Equal("diagnostic_details_unavailable", safeMessage.Code);
        Assert.Equal("A safe diagnostic detail is unavailable.", safeMessage.Text);
        AssertSecretFree(JsonSerializer.Serialize(safeMessage));
    }

    [Fact]
    public void RecordFailure_WhenRawDiagnosticContainsSecretLikeValues_EmitsOnlySafePersistenceAndStructuredLogFields()
    {
        var logger = new CapturingLogger<SafeOperationalDiagnosticRecorder>();
        var recorder = new SafeOperationalDiagnosticRecorder(FixtureSafeMessageCatalog.LoadEmbedded(), logger);
        var investigation = CreateAcquiringInvestigation();

        var safeDiagnostic = recorder.RecordFailure(
            investigation,
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 20, 0, 2, TimeSpan.Zero)),
            new RawDiagnosticInput(
                DiagnosticKind.RequestTimedOut,
                $"Authorization: Bearer {RedactionSentinel}; response body: {RedactionSentinel}",
                $"Copernicus__ClientSecret={RedactionSentinel}; ConnectionStrings__DarkVessels=Host=localhost;Password={RedactionSentinel}"));

        Assert.Equal("timeout", safeDiagnostic.FailureCategory);
        Assert.Equal("source_request_timed_out", safeDiagnostic.SafeMessageCode);
        Assert.Equal("The source request timed out.", safeDiagnostic.SafeMessageText);
        Assert.Equal(
            ["FailureCategory", "SafeMessageCode", "SafeMessageText"],
            typeof(SafeOperationalDiagnostic).GetProperties().Select(property => property.Name).Order());
        Assert.Equal(InvestigationState.Failed, investigation.State);
        Assert.Equal("timeout", investigation.FailureCategory);
        Assert.Equal("source_request_timed_out", investigation.SafeMessageCode);
        AssertSecretFree(JsonSerializer.Serialize(safeDiagnostic));
        AssertSecretFree(JsonSerializer.Serialize(investigation.Events.Last()));

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.LogLevel);
        Assert.Null(entry.Exception);
        Assert.Contains("timeout", entry.RenderedMessage, StringComparison.Ordinal);
        Assert.Contains("source_request_timed_out", entry.StructuredState, StringComparison.Ordinal);
        AssertSecretFree(entry.RenderedMessage);
        AssertSecretFree(entry.StructuredState);
    }

    [Fact]
    public void RecordFailure_WhenDiagnosticKindIsNotAllowListed_UsesTheGenericSafeFallback()
    {
        var recorder = new SafeOperationalDiagnosticRecorder(
            FixtureSafeMessageCatalog.LoadEmbedded(),
            new CapturingLogger<SafeOperationalDiagnosticRecorder>());

        var safeDiagnostic = recorder.RecordFailure(
            CreateAcquiringInvestigation(),
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 20, 0, 2, TimeSpan.Zero)),
            new RawDiagnosticInput(
                (DiagnosticKind)999,
                $"raw failure {RedactionSentinel}",
                $"ConnectionStrings__DarkVessels={RedactionSentinel}"));

        Assert.Equal("unclassified", safeDiagnostic.FailureCategory);
        Assert.Equal("diagnostic_details_unavailable", safeDiagnostic.SafeMessageCode);
        Assert.Equal("A safe diagnostic detail is unavailable.", safeDiagnostic.SafeMessageText);
        AssertSecretFree(JsonSerializer.Serialize(safeDiagnostic));
    }

    private static Investigation CreateAcquiringInvestigation()
    {
        var investigation = Investigation.CreateQueued(
            Guid.Parse("1af1d5b9-f0d2-4400-ae59-911ae11899f3"),
            Guid.Parse("f0c2f55e-4c85-43c4-a88a-7822626ed756"),
            "fixture",
            fixtureOutcome: null,
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 20, 0, 0, TimeSpan.Zero)));
        investigation.StartAcquiring(
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 20, 0, 1, TimeSpan.Zero)));
        return investigation;
    }

    private static void AssertSecretFree(string value)
    {
        Assert.DoesNotContain(RedactionSentinel, value, StringComparison.Ordinal);
        Assert.DoesNotContain("Authorization", value, StringComparison.Ordinal);
        Assert.DoesNotContain("Copernicus__ClientSecret", value, StringComparison.Ordinal);
        Assert.DoesNotContain("ConnectionStrings__DarkVessels", value, StringComparison.Ordinal);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<CapturedLogEntry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(new CapturedLogEntry(
                logLevel,
                formatter(state, exception),
                string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}", state),
                exception));
        }
    }

    private sealed record CapturedLogEntry(
        LogLevel LogLevel,
        string RenderedMessage,
        string StructuredState,
        Exception? Exception);

}
