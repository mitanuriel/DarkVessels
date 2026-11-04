using DarkVessels.Domain.Investigations;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.Persistence;

public sealed class DataSelectionDbContext(DbContextOptions<DataSelectionDbContext> options) : DbContext(options)
{
    public DbSet<PersistedDataSelection> DataSelections => Set<PersistedDataSelection>();

    public DbSet<Investigation> Investigations => Set<Investigation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("postgis");

        var dataSelection = modelBuilder.Entity<PersistedDataSelection>();
        dataSelection.ToTable("data_selections");
        dataSelection.HasKey(selection => selection.Id);
        dataSelection.Property(selection => selection.OwnerUserId).HasMaxLength(128).IsRequired();
        dataSelection.Property(selection => selection.OrganisationId).HasMaxLength(128).IsRequired();
        dataSelection.Property(selection => selection.SourceMode).HasMaxLength(32).IsRequired();
        dataSelection.Property(selection => selection.RequestedCollections)
            .HasColumnType("text[]")
            .IsRequired();
        dataSelection.Property(selection => selection.AreaOfInterest)
            .HasColumnType("geometry(Polygon,4326)")
            .IsRequired();

        var investigation = modelBuilder.Entity<Investigation>();
        investigation.ToTable("investigations");
        investigation.HasKey(item => item.Id);
        investigation.Property(item => item.SourceMode).HasMaxLength(32).IsRequired();
        investigation.Property(item => item.FixtureOutcome).HasMaxLength(64);
        investigation.Property(item => item.SafeMessageCode).HasMaxLength(128);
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

    public string SourceMode { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public string[] RequestedCollections { get; set; } = [];

    public Polygon AreaOfInterest { get; set; } = null!;
}
