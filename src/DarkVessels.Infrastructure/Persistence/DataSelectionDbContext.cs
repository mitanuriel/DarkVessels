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

    public DbSet<InvestigationPerformanceEvidence> InvestigationPerformanceEvidence =>
        Set<InvestigationPerformanceEvidence>();

    public DbSet<InvestigationEvent> InvestigationEvents => Set<InvestigationEvent>();

    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();

    public DbSet<OperationalReview> OperationalReviews => Set<OperationalReview>();

    public DbSet<WorkerHeartbeat> WorkerHeartbeats => Set<WorkerHeartbeat>();

    public DbSet<PreviewTemporaryFileCleanupAudit> PreviewTemporaryFileCleanupAudits =>
        Set<PreviewTemporaryFileCleanupAudit>();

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
        selectedOffer.Property(snapshot => snapshot.TileCloudPercent)
            .HasColumnName("selected_offer_tile_cloud_percent");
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
            .IsRequired(false);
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

        var operationalReview = modelBuilder.Entity<OperationalReview>();
        operationalReview.ToTable("operational_reviews");
        operationalReview.HasKey(review => review.PurchaseOrderId);
        operationalReview.Property(review => review.ReviewerUserId).HasMaxLength(128).IsRequired();
        operationalReview.Property(review => review.ReviewedAtUtc).IsRequired();
        operationalReview.Property(review => review.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();
        purchaseOrder.HasOne(order => order.OperationalReview)
            .WithOne()
            .HasForeignKey<OperationalReview>(review => review.PurchaseOrderId)
            .HasConstraintName("fk_operational_reviews_purchase_orders_purchase_order_id")
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();

        var investigation = modelBuilder.Entity<Investigation>();
        investigation.ToTable("investigations");
        investigation.HasKey(item => item.Id);
        investigation.Property(item => item.CorrelationId).IsRequired();
        investigation.HasIndex(item => item.CorrelationId)
            .IsUnique()
            .HasDatabaseName("ux_investigations_correlation_id");
        investigation.Property(item => item.SourceMode).HasMaxLength(32).IsRequired();
        investigation.Property(item => item.FixtureOutcome).HasMaxLength(64);
        investigation.Property(item => item.SafeMessageCode).HasMaxLength(128);
        investigation.Property(item => item.FailureCategory).HasMaxLength(128);
        investigation.Property(item => item.RetryCount).HasDefaultValue(0).IsRequired();
        investigation.Property(item => item.NextAttemptAtUtc);
        investigation.Property(item => item.PurchaseOrderId).IsRequired();
        investigation.HasIndex(item => item.PurchaseOrderId)
            .IsUnique()
            .HasDatabaseName("ux_investigations_purchase_order_id");
        investigation.HasIndex(item => new { item.SourceMode, item.State, item.NextAttemptAtUtc })
            .HasDatabaseName("ix_investigations_live_retry_claim");
        purchaseOrder.HasOne(order => order.Investigation)
            .WithOne()
            .HasForeignKey<Investigation>(item => item.PurchaseOrderId)
            .HasConstraintName("fk_investigations_purchase_orders_purchase_order_id")
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();

        var investigationEvent = modelBuilder.Entity<InvestigationEvent>();
        investigationEvent.ToTable("investigation_events");
        investigationEvent.HasKey(item => new { item.InvestigationId, item.Sequence });
        investigationEvent.Property(item => item.CorrelationId).IsRequired();
        investigationEvent.Property(item => item.OccurredAtUtc).IsRequired();
        investigationEvent.Property(item => item.State)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();
        investigationEvent.Property(item => item.SourceMode).HasMaxLength(32).IsRequired();
        investigationEvent.Property(item => item.FailureCategory).HasMaxLength(128);
        investigationEvent.Property(item => item.SafeMessageCode).HasMaxLength(128);
        investigationEvent.HasIndex(item => new { item.CorrelationId, item.Sequence })
            .HasDatabaseName("ix_investigation_events_correlation_id_sequence");
        investigationEvent.HasIndex(item => new { item.InvestigationId, item.OccurredAtUtc })
            .HasDatabaseName("ix_investigation_events_investigation_occurred_at_utc");
        investigation.HasMany(item => item.Events)
            .WithOne()
            .HasForeignKey(item => item.InvestigationId)
            .HasConstraintName("fk_investigation_events_investigations_investigation_id")
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
        investigation.Navigation(item => item.Events).UsePropertyAccessMode(PropertyAccessMode.Field);

        var investigationResult = modelBuilder.Entity<InvestigationResult>();
        investigationResult.ToTable("investigation_results");
        investigationResult.HasKey(result => result.InvestigationId);
        investigationResult.Property(result => result.ResultId).HasMaxLength(128).IsRequired();
        investigationResult.Property(result => result.SourceMode).HasMaxLength(32).IsRequired();
        investigationResult.Property(result => result.SourceIdentifier).HasMaxLength(256).IsRequired();
        investigationResult.Property(result => result.AcquiredAtUtc).IsRequired();
        investigationResult.Property(result => result.PreviewReference).HasMaxLength(512).IsRequired();
        investigationResult.Property(result => result.ProcessingSummary).HasMaxLength(1024).IsRequired();
        investigationResult.Property(result => result.MarkerSetId).HasMaxLength(128).IsRequired(false);
        investigation.HasOne(item => item.Result)
            .WithOne()
            .HasForeignKey<InvestigationResult>(result => result.InvestigationId)
            .HasConstraintName("fk_investigation_results_investigations_investigation_id")
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        var performanceEvidence = modelBuilder.Entity<InvestigationPerformanceEvidence>();
        performanceEvidence.ToTable("investigation_performance_evidence");
        performanceEvidence.HasKey(item => item.InvestigationId);
        performanceEvidence.Property(item => item.CatalogueQueryDuration);
        performanceEvidence.Property(item => item.AcquisitionDuration);
        performanceEvidence.Property(item => item.ProcessingDuration);
        performanceEvidence.Property(item => item.TotalJobDuration);
        performanceEvidence.Property(item => item.QueueAge);
        performanceEvidence.Property(item => item.RetryCount);
        performanceEvidence.Property(item => item.ProductCount);
        performanceEvidence.Property(item => item.TransferredOrProducedByteCount);
        performanceEvidence.Property(item => item.MaximumPreviewWidthPixels);
        performanceEvidence.Property(item => item.MaximumPreviewHeightPixels);
        performanceEvidence.Property(item => item.MaximumPreviewBytes);
        performanceEvidence.Property(item => item.AcquisitionTimeout);
        investigation.HasOne(item => item.PerformanceEvidence)
            .WithOne()
            .HasForeignKey<InvestigationPerformanceEvidence>(item => item.InvestigationId)
            .HasConstraintName("fk_investigation_performance_evidence_investigations_investigation_id")
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        var workerHeartbeat = modelBuilder.Entity<WorkerHeartbeat>();
        workerHeartbeat.ToTable("worker_heartbeats");
        workerHeartbeat.HasKey(heartbeat => heartbeat.WorkerName);
        workerHeartbeat.Property(heartbeat => heartbeat.WorkerName)
            .HasMaxLength(128)
            .IsRequired();
        workerHeartbeat.Property(heartbeat => heartbeat.LastSuccessfulCycleAtUtc)
            .IsRequired();

        var previewTemporaryFileCleanupAudit = modelBuilder.Entity<PreviewTemporaryFileCleanupAudit>();
        previewTemporaryFileCleanupAudit.ToTable("preview_temporary_file_cleanup_audits");
        previewTemporaryFileCleanupAudit.HasKey(audit => audit.Id);
        previewTemporaryFileCleanupAudit.Property(audit => audit.RecordedAtUtc).IsRequired();
        previewTemporaryFileCleanupAudit.Property(audit => audit.StaleBeforeUtc).IsRequired();
        previewTemporaryFileCleanupAudit.Property(audit => audit.EligibleFileCount).IsRequired();
        previewTemporaryFileCleanupAudit.Property(audit => audit.DeletedFileCount).IsRequired();
        previewTemporaryFileCleanupAudit.Property(audit => audit.FailedFileCount).IsRequired();
        previewTemporaryFileCleanupAudit.Property(audit => audit.OutcomeCode)
            .HasMaxLength(32)
            .IsRequired();
        previewTemporaryFileCleanupAudit.HasIndex(audit => audit.RecordedAtUtc)
            .HasDatabaseName("ix_preview_temporary_file_cleanup_audits_recorded_at_utc");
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

public sealed class WorkerHeartbeat
{
    public string WorkerName { get; set; } = string.Empty;

    public DateTimeOffset LastSuccessfulCycleAtUtc { get; set; }
}
