using DarkVessels.Domain.Selections;

namespace DarkVessels.Domain.Tests.Selections;

public sealed class AoiAreaLimitTests
{
    [Fact]
    public void Constructor_WhenMaximumSquareKilometresIsPositiveAndFinite_StoresTheValue()
    {
        var limit = new AoiAreaLimit(maximumSquareKilometres: 25);

        Assert.Equal(25, limit.MaximumSquareKilometres);
    }

    [Theory]
    [MemberData(nameof(InvalidMaximumSquareKilometres))]
    public void Constructor_WhenMaximumSquareKilometresIsNotPositiveAndFinite_RejectsInvalidConfiguration(
        double maximumSquareKilometres)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new AoiAreaLimit(maximumSquareKilometres));
    }

    public static IEnumerable<object[]> InvalidMaximumSquareKilometres()
    {
        yield return [0d];
        yield return [-1d];
        yield return [double.NaN];
        yield return [double.PositiveInfinity];
        yield return [double.NegativeInfinity];
    }
}
