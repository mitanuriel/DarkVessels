namespace DarkVessels.Domain.Selections;

/// <summary>
/// The configured maximum area allowed for one area-of-interest request.
/// Geographic area is evaluated by the authoritative spatial-validation boundary.
/// </summary>
public sealed class AoiAreaLimit
{
    public AoiAreaLimit(double maximumSquareKilometres)
    {
        if (!double.IsFinite(maximumSquareKilometres) || maximumSquareKilometres <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumSquareKilometres),
                "The maximum AOI area in square kilometres must be positive and finite.");
        }

        MaximumSquareKilometres = maximumSquareKilometres;
    }

    public double MaximumSquareKilometres { get; }
}

public sealed record SpatialPolygonValidationResult(SpatialPolygonValidationError? Error)
{
    public bool IsValid => Error is null;
}

public sealed record SpatialPolygonValidationError(string Field, string Code);
