using DarkVessels.Domain.Access;
using DarkVessels.Domain.Selections;
using DarkVessels.Domain.Sources;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.Selections;

/// <summary>
/// The narrow durable-write boundary for a selection whose web input has already
/// passed structural, date-range, and collection validation.
/// </summary>
public interface IDataSelectionCreationService
{
    Task<SelectionCreationResult> CreateAsync(
        SelectionCreationRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Contains only trusted identity and domain values so Infrastructure does not
/// depend on the Web-layer draft DTO.
/// </summary>
public sealed record SelectionCreationRequest(
    RequestingUser RequestingUser,
    Wgs84PolygonInput AreaOfInterest,
    DateRange DateRange,
    RequestedCollections Collections);

public sealed record SelectionCreationResult(
    Guid? SelectionId,
    SpatialPolygonValidationError? Error)
{
    public bool IsCreated => SelectionId is not null && Error is null;

    public static SelectionCreationResult Created(Guid selectionId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(selectionId, Guid.Empty);
        return new(selectionId, null);
    }

    public static SelectionCreationResult Rejected(SpatialPolygonValidationError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new(null, error);
    }
}

/// <summary>
/// Validates the AOI against PostGIS before it writes one owned selection. The
/// owner and organisation always come from trusted identity, never request input.
/// </summary>
public sealed class DataSelectionCreationService(
    DbContextOptions<DataSelectionDbContext> options,
    PostGisAoiValidator postGisAoiValidator,
    AoiAreaLimit aoiAreaLimit,
    SourcePolicySnapshot sourcePolicySnapshot) : IDataSelectionCreationService
{
    public async Task<SelectionCreationResult> CreateAsync(
        SelectionCreationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.RequestingUser);
        ArgumentNullException.ThrowIfNull(request.AreaOfInterest);
        ArgumentNullException.ThrowIfNull(request.DateRange);
        ArgumentNullException.ThrowIfNull(request.Collections);

        if (request.RequestingUser.Role is not (PlatformRole.Buyer or PlatformRole.MaritimeAnalyst))
        {
            throw new UnauthorizedAccessException("The requesting role cannot create data selections.");
        }

        var spatialValidation = await postGisAoiValidator.ValidateAsync(
            request.AreaOfInterest,
            aoiAreaLimit,
            cancellationToken);
        if (!spatialValidation.IsValid)
        {
            return SelectionCreationResult.Rejected(spatialValidation.Error!);
        }

        var selection = new PersistedDataSelection
        {
            Id = Guid.NewGuid(),
            OwnerUserId = request.RequestingUser.UserId,
            OrganisationId = request.RequestingUser.OrganisationId,
            SourceMode = sourcePolicySnapshot.Mode,
            StartDate = request.DateRange.Start,
            EndDate = request.DateRange.End,
            RequestedCollections = request.Collections.Values.ToArray(),
            AreaOfInterest = CreatePolygon(request.AreaOfInterest)
        };

        await using var database = new DataSelectionDbContext(options);
        database.DataSelections.Add(selection);
        await database.SaveChangesAsync(cancellationToken);

        return SelectionCreationResult.Created(selection.Id);
    }

    private static Polygon CreatePolygon(Wgs84PolygonInput polygon)
    {
        var geometryFactory = new GeometryFactory(new PrecisionModel(), srid: 4326);
        return geometryFactory.CreatePolygon(
            polygon.Positions
                .Select(position => new Coordinate(position.Longitude, position.Latitude))
                .ToArray());
    }
}
