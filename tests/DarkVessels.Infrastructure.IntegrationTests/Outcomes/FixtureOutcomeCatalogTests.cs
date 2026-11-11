using DarkVessels.Infrastructure.Outcomes;

namespace DarkVessels.Infrastructure.IntegrationTests.Outcomes;

public sealed class FixtureOutcomeCatalogTests
{
    [Fact]
    public void Find_WhenKnownNoDataOutcomeIsRequested_ReturnsItsSafeTerminalDescriptor()
    {
        var catalog = FixtureOutcomeCatalog.LoadEmbedded();

        var outcome = catalog.Find("outcome-no-data");

        Assert.NotNull(outcome);
        Assert.Equal(FixtureOutcomeKind.NoData, outcome.Kind);
        Assert.Equal("no_matching_renderable_result", outcome.SafeMessageCode);
        Assert.Null(outcome.FailureCategory);
        Assert.Null(outcome.SuccessResult);
    }

    [Fact]
    public void Find_WhenKnownSucceededOutcomeIsRequested_ReturnsItsFixtureOnlyResultDescriptor()
    {
        var catalog = FixtureOutcomeCatalog.LoadEmbedded();

        var outcome = catalog.Find("outcome-success-s1");

        Assert.NotNull(outcome);
        Assert.Equal(FixtureOutcomeKind.Succeeded, outcome.Kind);
        var result = Assert.IsType<FixtureSucceededResult>(outcome.SuccessResult);
        Assert.Equal("fixture-result-s1-success", result.ResultId);
        Assert.Equal("fixture://v1/previews/fixture-s1-demo.svg", result.PreviewReference);
        Assert.Contains("Simulated fixture processing", result.ProcessingSummary, StringComparison.Ordinal);
        Assert.Equal("markers-fixture-s1-success", result.MarkerSetId);
    }

    [Theory]
    [InlineData("failure-provider-unavailable", "provider_unavailable", "source_temporarily_unavailable")]
    [InlineData("failure-request-rejected", "request_rejected", "source_rejected_request")]
    [InlineData("failure-timeout", "timeout", "source_request_timed_out")]
    [InlineData("failure-authentication-or-configuration", "authentication_or_configuration", "live_source_not_configured")]
    [InlineData("failure-rate-limited", "rate_limited", "source_rate_limited")]
    [InlineData("failure-malformed-response", "malformed_response", "source_response_invalid")]
    public void Find_WhenKnownFailedOutcomeIsRequested_ReturnsOnlyNormalisedSafeFailureFields(
        string outcomeId,
        string failureCategory,
        string safeMessageCode)
    {
        var catalog = FixtureOutcomeCatalog.LoadEmbedded();

        var outcome = catalog.Find(outcomeId);

        Assert.NotNull(outcome);
        Assert.Equal(FixtureOutcomeKind.Failed, outcome.Kind);
        Assert.Equal(failureCategory, outcome.FailureCategory);
        Assert.Equal(safeMessageCode, outcome.SafeMessageCode);
        Assert.Null(outcome.SuccessResult);
    }

    [Fact]
    public void Find_WhenOutcomeIsUnknown_ReturnsNoDescriptor()
    {
        var catalog = FixtureOutcomeCatalog.LoadEmbedded();

        var outcome = catalog.Find("outcome-not-in-fixture-contract");

        Assert.Null(outcome);
    }
}
