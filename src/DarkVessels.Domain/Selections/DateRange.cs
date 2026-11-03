namespace DarkVessels.Domain.Selections;

public sealed class DateRange
{
    private DateRange(DateOnly start, DateOnly end)
    {
        Start = start;
        End = end;
    }

    public DateOnly Start { get; }

    public DateOnly End { get; }

    public static DateRangeCreationResult TryCreate(DateOnly start, DateOnly end, DateRangeLimit limit)
    {
        ArgumentNullException.ThrowIfNull(limit);

        if (end < start)
        {
            return new(
                Value: null,
                Error: new DateRangeValidationError(
                    Field: "endDate",
                    Code: "end_before_start"));
        }

        var inclusiveDays = end.DayNumber - start.DayNumber + 1;
        if (inclusiveDays > limit.MaximumInclusiveDays)
        {
            return new(
                Value: null,
                Error: new DateRangeValidationError(
                    Field: "endDate",
                    Code: "date_range_exceeds_limit"));
        }

        return new(new DateRange(start, end), null);
    }
}

public sealed class DateRangeLimit
{
    public DateRangeLimit(int maximumInclusiveDays)
    {
        if (maximumInclusiveDays <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumInclusiveDays),
                "The maximum inclusive date-range length must be positive.");
        }

        MaximumInclusiveDays = maximumInclusiveDays;
    }

    public int MaximumInclusiveDays { get; }
}

public sealed record DateRangeCreationResult(
    DateRange? Value,
    DateRangeValidationError? Error)
{
    public bool IsValid => Value is not null;
}

public sealed record DateRangeValidationError(string Field, string Code);
