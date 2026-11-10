using DarkVessels.Domain.Access;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Infrastructure.Access;

public interface IDataSelectionReadService
{
    Task<IReadOnlyList<PersistedDataSelection>> ListVisibleAsync(
        RequestingUser requester,
        CancellationToken cancellationToken = default);

    Task<PersistedDataSelection?> FindVisibleAsync(
        Guid selectionId,
        RequestingUser requester,
        CancellationToken cancellationToken = default);
}

public sealed class DataSelectionReadService(DbContextOptions<DataSelectionDbContext> options) : IDataSelectionReadService
{
    public async Task<IReadOnlyList<PersistedDataSelection>> ListVisibleAsync(
        RequestingUser requester,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requester);

        await using var database = new DataSelectionDbContext(options);
        return await DataSelectionVisibility.VisibleTo(database.DataSelections.AsNoTracking(), requester)
            .OrderBy(selection => selection.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<PersistedDataSelection?> FindVisibleAsync(
        Guid selectionId,
        RequestingUser requester,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(selectionId, Guid.Empty);
        ArgumentNullException.ThrowIfNull(requester);

        await using var database = new DataSelectionDbContext(options);
        return await DataSelectionVisibility.VisibleTo(database.DataSelections.AsNoTracking(), requester)
            .SingleOrDefaultAsync(selection => selection.Id == selectionId, cancellationToken);
    }
}

internal static class DataSelectionVisibility
{
    public static IQueryable<PersistedDataSelection> VisibleTo(
        IQueryable<PersistedDataSelection> selections,
        RequestingUser requester)
    {
        ArgumentNullException.ThrowIfNull(selections);
        ArgumentNullException.ThrowIfNull(requester);

        return requester.Role switch
        {
            PlatformRole.Buyer => selections.Where(selection =>
                selection.OwnerUserId == requester.UserId &&
                selection.OrganisationId == requester.OrganisationId),
            PlatformRole.MaritimeAnalyst => selections.Where(selection =>
                selection.OrganisationId == requester.OrganisationId),
            _ => selections.Where(_ => false)
        };
    }
}
