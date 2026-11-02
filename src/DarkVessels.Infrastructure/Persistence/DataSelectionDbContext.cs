using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.Persistence;

public sealed class DataSelectionDbContext(DbContextOptions<DataSelectionDbContext> options) : DbContext(options)
{
    public DbSet<PersistedDataSelection> DataSelections => Set<PersistedDataSelection>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("postgis");

        var dataSelection = modelBuilder.Entity<PersistedDataSelection>();
        dataSelection.ToTable("data_selections");
        dataSelection.HasKey(selection => selection.Id);
        dataSelection.Property(selection => selection.OwnerUserId).HasMaxLength(128).IsRequired();
        dataSelection.Property(selection => selection.OrganisationId).HasMaxLength(128).IsRequired();
        dataSelection.Property(selection => selection.RequestedCollection).HasMaxLength(32).IsRequired();
        dataSelection.Property(selection => selection.AreaOfInterest)
            .HasColumnType("geometry(Polygon,4326)")
            .IsRequired();
    }
}

public static class DataSelectionDbContextOptions
{
    public static DbContextOptions<DataSelectionDbContext> CreateForPostgres(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        return new DbContextOptionsBuilder<DataSelectionDbContext>()
            .UseNpgsql(connectionString, postgreSqlOptions => postgreSqlOptions.UseNetTopologySuite())
            .Options;
    }
}

public sealed class PersistedDataSelection
{
    public Guid Id { get; set; }

    public string OwnerUserId { get; set; } = string.Empty;

    public string OrganisationId { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public string RequestedCollection { get; set; } = string.Empty;

    public Polygon AreaOfInterest { get; set; } = null!;
}
