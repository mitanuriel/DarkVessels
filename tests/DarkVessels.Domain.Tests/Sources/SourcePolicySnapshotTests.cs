using DarkVessels.Domain.Sources;

namespace DarkVessels.Domain.Tests.Sources;

public sealed class SourcePolicySnapshotTests
{
    [Fact]
    public void CreateFixtureOnly_WhenFixtureModeIsConfigured_ReturnsCanonicalFixtureSnapshot()
    {
        var snapshot = SourcePolicySnapshot.CreateFixtureOnly("Fixture", liveEnabled: false);

        Assert.Equal("fixture", snapshot.Mode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("live")]
    [InlineData("unsupported")]
    public void CreateFixtureOnly_WhenModeIsNotFixture_RejectsConfiguration(string configuredMode)
    {
        Assert.Throws<ArgumentException>(() =>
            SourcePolicySnapshot.CreateFixtureOnly(configuredMode, liveEnabled: false));
    }

    [Fact]
    public void CreateFixtureOnly_WhenModeIsMissing_RejectsConfiguration()
    {
        Assert.Throws<ArgumentException>(() =>
            SourcePolicySnapshot.CreateFixtureOnly(null, liveEnabled: false));
    }

    [Fact]
    public void CreateFixtureOnly_WhenLiveIsEnabled_RejectsConfiguration()
    {
        Assert.Throws<ArgumentException>(() =>
            SourcePolicySnapshot.CreateFixtureOnly("fixture", liveEnabled: true));
    }
}
