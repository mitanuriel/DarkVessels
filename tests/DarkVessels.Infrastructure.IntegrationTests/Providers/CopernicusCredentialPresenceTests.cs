using DarkVessels.Infrastructure.Providers;

namespace DarkVessels.Infrastructure.IntegrationTests.Providers;

public sealed class CopernicusCredentialPresenceTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData(null, "test-client-secret")]
    [InlineData("test-client-id", null)]
    [InlineData("", "test-client-secret")]
    [InlineData("test-client-id", "")]
    [InlineData("  ", "test-client-secret")]
    [InlineData("test-client-id", "  ")]
    public void IsComplete_WhenEitherCredentialValueIsMissingOrWhitespace_ReturnsFalse(
        string? clientId,
        string? clientSecret)
    {
        Assert.False(CopernicusCredentialPresence.IsComplete(clientId, clientSecret));
    }

    [Fact]
    public void IsComplete_WhenBothCredentialValuesAreNonWhitespace_ReturnsTrue()
    {
        Assert.True(CopernicusCredentialPresence.IsComplete("test-client-id", "test-client-secret"));
    }
}
