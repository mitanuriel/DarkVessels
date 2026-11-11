using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.Persistence;

public sealed class DataSelectionDbContext(DbContextOptions<DataSelectionDbContext> options) : DbContext(options)
{
    public DbSet<PersistedDataSelection> DataSelections => Set<PersistedDataSelection>();

    public DbSet<Investigation> Investigations => Set<Investigation>();

    public DbSet<InvestigationResult> InvestigationResults => Set<InvestigationResult>();

    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();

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

        var purchaseOrder = modelBuilder.Entity<PurchaseOrder>();
        purchaseOrder.ToTable("purchase_orders");
        purchaseOrder.HasKey(order => order.Id);
        purchaseOrder.Property(order => order.CheckoutConfirmationId).IsRequired();
        purchaseOrder.HasIndex(order => order.CheckoutConfirmationId)
            .IsUnique()
            .HasDatabaseName("ux_purchase_orders_checkout_confirmation_id");
        purchaseOrder.Property(order => order.OwnerUserId).HasMaxLength(128).IsRequired();
        purchaseOrder.Property(order => order.OrganisationId).HasMaxLength(128).IsRequired();
        purchaseOrder.HasOne<PersistedDataSelection>()
            .WithMany()
            .HasForeignKey(order => order.SelectionId)
            .HasConstraintName("fk_purchase_orders_data_selections_selection_id")
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();

        var selectedOffer = purchaseOrder.OwnsOne(order => order.SelectedOffer);
        selectedOffer.Property(snapshot => snapshot.SourceMode)
            .HasColumnName("selected_offer_source_mode")
            .HasMaxLength(32)
            .IsRequired();
        selectedOffer.Property(snapshot => snapshot.OfferId)
            .HasColumnName("selected_offer_id")
            .HasMaxLength(128)
            .IsRequired();
        selectedOffer.Property(snapshot => snapshot.Collection)
            .HasColumnName("selected_offer_collection")
            .HasMaxLength(32)
            .IsRequired();
        selectedOffer.Property(snapshot => snapshot.AcquiredAtUtc)
            .HasColumnName("selected_offer_acquired_at_utc")
            .IsRequired();
        selectedOffer.Property(snapshot => snapshot.SourceIdentifier)
            .HasColumnName("selected_offer_source_identifier")
            .HasMaxLength(256)
            .IsRequired();
        selectedOffer.Property(snapshot => snapshot.FixtureOutcomeId)
            .HasColumnName("selected_offer_fixture_outcome_id")
            .HasMaxLength(128)
            .IsRequired();
        selectedOffer.Navigation(snapshot => snapshot.SpatialContext).IsRequired();
        var spatialContext = selectedOffer.OwnsOne(snapshot => snapshot.SpatialContext);
        spatialContext.Property(context => context.MinimumLongitude)
            .HasColumnName("selected_offer_minimum_longitude")
            .IsRequired();
        spatialContext.Property(context => context.MinimumLatitude)
            .HasColumnName("selected_offer_minimum_latitude")
            .IsRequired();
        spatialContext.Property(context => context.MaximumLongitude)
            .HasColumnName("selected_offer_maximum_longitude")
            .IsRequired();
        spatialContext.Property(context => context.MaximumLatitude)
            .HasColumnName("selected_offer_maximum_latitude")
            .IsRequired();
        selectedOffer.Navigation(snapshot => snapshot.SimulatedQuote).IsRequired();
        var simulatedQuote = selectedOffer.OwnsOne(snapshot => snapshot.SimulatedQuote);
        simulatedQuote.Property(quote => quote.Currency)
            .HasColumnName("simulated_quote_currency")
            .HasMaxLength(3)
            .IsRequired();
        simulatedQuote.Property(quote => quote.Amount)
            .HasColumnName("simulated_quote_amount")
            .HasPrecision(12, 2)
            .IsRequired();
        simulatedQuote.Property(quote => quote.Label)
            .HasColumnName("simulated_quote_label")
            .HasMaxLength(128)
            .IsRequired();
        purchaseOrder.Navigation(order => order.SelectedOffer).IsRequired();

        var investigation = modelBuilder.Entity<Investigation>();
        investigation.ToTable("investigations");
        investigation.HasKey(item => item.Id);
        investigation.Property(item => item.SourceMode).HasMaxLength(32).IsRequired();
        investigation.Property(item => item.FixtureOutcome).HasMaxLength(64);
        investigation.Property(item => item.SafeMessageCode).HasMaxLength(128);
        investigation.Property(item => item.FailureCategory).HasMaxLength(128);
        investigation.Property(item => item.PurchaseOrderId).IsRequired();
        investigation.HasIndex(item => item.PurchaseOrderId)
            .IsUnique()
            .HasDatabaseName("ux_investigations_purchase_order_id");
        purchaseOrder.HasOne(order => order.Investigation)
            .WithOne()
            .HasForeignKey<Investigation>(item => item.PurchaseOrderId)
            .HasConstraintName("fk_investigations_purchase_orders_purchase_order_id")
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();

        var investigationResult = modelBuilder.Entity<InvestigationResult>();
        investigationResult.ToTable("investigation_results");
        investigationResult.HasKey(result => result.InvestigationId);
        investigationResult.Property(result => result.ResultId).HasMaxLength(128).IsRequired();
        investigationResult.Property(result => result.SourceMode).HasMaxLength(32).IsRequired();
        investigationResult.Property(result => result.SourceIdentifier).HasMaxLength(256).IsRequired();
        investigationResult.Property(result => result.AcquiredAtUtc).IsRequired();
        investigationResult.Property(result => result.PreviewReference).HasMaxLength(512).IsRequired();
        investigationResult.Property(result => result.ProcessingSummary).HasMaxLength(1024).IsRequired();
        investigationResult.Property(result => result.MarkerSetId).HasMaxLength(128).IsRequired();
        investigation.HasOne(item => item.Result)
            .WithOne()
            .HasForeignKey<InvestigationResult>(result => result.InvestigationId)
            .HasConstraintName("fk_investigation_results_investigations_investigation_id")
            .OnDelete(DeleteBehavior.Cascade)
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

    public string SourceMode { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public string[] RequestedCollections { get; set; } = [];

    public Polygon AreaOfInterest { get; set; } = null!;
}
