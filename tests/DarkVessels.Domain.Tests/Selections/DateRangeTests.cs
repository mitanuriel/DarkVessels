using DarkVessels.Domain.Selections;

namespace DarkVessels.Domain.Tests.Selections;

public sealed class DateRangeTests
{
    private static readonly DateRangeLimit ThirtyOneInclusiveDays = new(maximumInclusiveDays: 31);

    [Fact]
    public void TryCreate_WhenStartAndEndAreTheSameDay_AcceptsOneInclusiveDay()
    {
        var day = new DateOnly(2024, 9, 9);

        var result = DateRange.TryCreate(day, day, ThirtyOneInclusiveDays);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void TryCreate_WhenEndPrecedesStart_ReturnsEndDateFieldError()
    {
        var result = DateRange.TryCreate(
            start: new DateOnly(2024, 10, 10),
            end: new DateOnly(2024, 9, 9),
            limit: ThirtyOneInclusiveDays);

        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal("endDate", result.Error.Field);
        Assert.Equal("end_before_start", result.Error.Code);
    }

    [Fact]
    public void TryCreate_WhenRangeIsExactlyTheInclusiveConfiguredLimit_ReturnsTheRange()
    {
        var result = DateRange.TryCreate(
            start: new DateOnly(2024, 9, 9),
            end: new DateOnly(2024, 10, 9),
            limit: ThirtyOneInclusiveDays);

        Assert.True(result.IsValid);
        Assert.NotNull(result.Value);
        Assert.Null(result.Error);
        Assert.Equal(new DateOnly(2024, 9, 9), result.Value.Start);
        Assert.Equal(new DateOnly(2024, 10, 9), result.Value.End);
    }

    [Fact]
    public void TryCreate_WhenInclusiveRangeExceedsConfiguredLimit_ReturnsEndDateFieldError()
    {
        var result = DateRange.TryCreate(
            start: new DateOnly(2024, 9, 9),
            end: new DateOnly(2024, 10, 10),
            limit: ThirtyOneInclusiveDays);

        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
        Assert.Equal("endDate", result.Error.Field);
        Assert.Equal("date_range_exceeds_limit", result.Error.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void DateRangeLimit_WhenMaximumInclusiveDaysIsNotPositive_RejectsInvalidConfiguration(
        int maximumInclusiveDays)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new DateRangeLimit(maximumInclusiveDays));
    }
}
