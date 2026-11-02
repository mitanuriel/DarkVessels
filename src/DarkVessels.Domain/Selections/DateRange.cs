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

    public static DateRangeCreationResult TryCreate(DateOnly start, DateOnly end)
    {
        if (end < start)
        {
            return new(
                Value: null,
                Error: new DateRangeValidationError(
                    Field: "endDate",
                    Code: "end_before_start"));
        }

        return new(new DateRange(start, end), null);
    }
}

public sealed record DateRangeCreationResult(
    DateRange? Value,
    DateRangeValidationError? Error)
{
    public bool IsValid => Value is not null;
}

public sealed record DateRangeValidationError(string Field, string Code);
