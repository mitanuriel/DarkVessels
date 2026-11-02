using DarkVessels.Domain.Selections;

namespace DarkVessels.Domain.Tests.Selections;

public sealed class DateRangeTests
{
    [Fact]
    public void TryCreate_WhenEndPrecedesStart_ReturnsEndDateFieldError()
    {
        var result = DateRange.TryCreate(
            start: new DateOnly(2024, 10, 10),
            end: new DateOnly(2024, 9, 9));

        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal("endDate", result.Error.Field);
        Assert.Equal("end_before_start", result.Error.Code);
    }
}
