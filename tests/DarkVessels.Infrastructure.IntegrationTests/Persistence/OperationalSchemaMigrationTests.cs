using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;
using Npgsql;

namespace DarkVessels.Infrastructure.IntegrationTests.Persistence;

[Collection("PostGIS")]
public sealed class OperationalSchemaMigrationTests
{
    private const string BaselineMigration =
        "20261116143713_InitialOperationalSchemaBaseline";
    private const string NullableSourceFieldsMigration =
        "20261116143740_AllowLiveSourceSpecificNulls";
    private const string PerformanceEvidenceMigration =
        "20261117102251_AddPerformanceEvidence";
    private const string OperationalReviewsMigration =
        "20261117104808_AddOperationalReviews";
    private const string OperationalLifecycleMeasurementsMigration =
        "20261117111536_AddOperationalLifecycleMeasurements";
    private const string BoundedLiveRetriesMigration =
        "20261117171130_AddBoundedLiveRetries";

    [OperationalMigrationPostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task MigrateAsync_FromEmptyDatabase_CreatesLatestSchemaThatPersistsLiveNullsAndIsIdempotent()
    {
        var options = CreateOptions();
        await using (var database = new DataSelectionDbContext(options))
        {
            await database.Database.EnsureDeletedAsync();
            await database.Database.MigrateAsync();

            Assert.Equal(
                [BaselineMigration, NullableSourceFieldsMigration, PerformanceEvidenceMigration, OperationalReviewsMigration, OperationalLifecycleMeasurementsMigration, BoundedLiveRetriesMigration],
                await database.Database.GetAppliedMigrationsAsync());
            Assert.Empty(await database.Database.GetPendingMigrationsAsync());

            database.DataSelections.Add(CreateLiveSelection());
            var liveOrder = CreateSucceededLiveOrder();
            liveOrder.Investigation.RecordPerformanceEvidence(InvestigationPerformanceEvidence.Create(new()
            {
                AcquisitionDuration = TimeSpan.FromMilliseconds(842),
                TotalJobDuration = TimeSpan.FromSeconds(2),
                QueueAge = TimeSpan.FromMinutes(1),
                RetryCount = 0,
                TransferredOrProducedByteCount = 28668,
                MaximumPreviewWidthPixels = 256,
                MaximumPreviewHeightPixels = 256,
                MaximumPreviewBytes = 2 * 1024 * 1024,
                AcquisitionTimeout = TimeSpan.FromSeconds(90)
            }));
            database.PurchaseOrders.Add(liveOrder);
            await database.SaveChangesAsync();

            await database.Database.MigrateAsync();
        }

        await using var verificationDatabase = new DataSelectionDbContext(options);
        var order = await verificationDatabase.PurchaseOrders
            .AsNoTracking()
            .Include(item => item.Investigation)
            .ThenInclude(investigation => investigation.Result)
            .SingleAsync();

        Assert.Null(order.SelectedOffer.FixtureOutcomeId);
        Assert.Null(Assert.IsType<InvestigationResult>(order.Investigation.Result).MarkerSetId);
        var evidence = await verificationDatabase.InvestigationPerformanceEvidence.SingleAsync();
        Assert.Null(evidence.CatalogueQueryDuration);
        Assert.Equal(TimeSpan.FromMilliseconds(842), evidence.AcquisitionDuration);
        Assert.Equal(TimeSpan.FromSeconds(2), evidence.TotalJobDuration);
        Assert.Equal(TimeSpan.FromMinutes(1), evidence.QueueAge);
        Assert.Equal(0, evidence.RetryCount);
        Assert.Equal(28668, evidence.TransferredOrProducedByteCount);
        Assert.Equal(256, evidence.MaximumPreviewWidthPixels);
        Assert.Equal(TimeSpan.FromSeconds(90), evidence.AcquisitionTimeout);
        Assert.Empty(await verificationDatabase.OperationalReviews.ToListAsync());
        Assert.Empty(await verificationDatabase.Database.GetPendingMigrationsAsync());
    }

    [OperationalMigrationPostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task MigrateAsync_ToBaseline_CreatesTheExactLegacyNullabilityBoundary()
    {
        var options = CreateOptions();
        await using var database = new DataSelectionDbContext(options);
        await database.Database.EnsureDeletedAsync();

        await database.GetService<IMigrator>().MigrateAsync(BaselineMigration);

        Assert.Equal([BaselineMigration], await database.Database.GetAppliedMigrationsAsync());
        Assert.False(await IsColumnNullableAsync(
            database,
            "purchase_orders",
            "selected_offer_fixture_outcome_id"));
        Assert.False(await IsColumnNullableAsync(
            database,
            "investigation_results",
            "MarkerSetId"));
    }

    [OperationalMigrationPostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task AdoptAndMigrateAsync_FromExactLegacySchema_PreservesFixtureDataAndAcceptsLiveNulls()
    {
        var options = CreateOptions();
        await using (var database = new DataSelectionDbContext(options))
        {
            await database.Database.EnsureDeletedAsync();
            await FrozenLegacyOperationalSchema.CreateAsync(database);

            database.DataSelections.Add(CreateFixtureSelection());
            database.PurchaseOrders.Add(CreateSucceededFixtureOrder());
            database.WorkerHeartbeats.Add(new WorkerHeartbeat
            {
                WorkerName = "fixture-investigation-worker",
                LastSuccessfulCycleAtUtc = new DateTimeOffset(
                    2026,
                    11,
                    16,
                    10,
                    5,
                    0,
                    TimeSpan.Zero)
            });
            await database.SaveChangesAsync();

            var adoptionStatus = await new OperationalSchemaBaselineAdopter(database).AdoptAsync();
            await database.Database.MigrateAsync();

            Assert.Equal(OperationalSchemaBaselineAdoptionStatus.Adopted, adoptionStatus);
            Assert.Equal(
                [BaselineMigration, NullableSourceFieldsMigration, PerformanceEvidenceMigration, OperationalReviewsMigration, OperationalLifecycleMeasurementsMigration, BoundedLiveRetriesMigration],
                await database.Database.GetAppliedMigrationsAsync());

            database.DataSelections.Add(CreateLiveSelection());
            database.PurchaseOrders.Add(CreateSucceededLiveOrder());
            await database.SaveChangesAsync();
        }

        await using var verificationDatabase = new DataSelectionDbContext(options);
        var fixtureOrder = await verificationDatabase.PurchaseOrders
            .AsNoTracking()
            .Include(item => item.Investigation)
            .ThenInclude(investigation => investigation.Result)
            .SingleAsync(item => item.Id == TestIds.FixtureOrder);
        var liveOrder = await verificationDatabase.PurchaseOrders
            .AsNoTracking()
            .Include(item => item.Investigation)
            .ThenInclude(investigation => investigation.Result)
            .SingleAsync(item => item.Id == TestIds.Order);

        Assert.Equal("success", fixtureOrder.SelectedOffer.FixtureOutcomeId);
        Assert.Equal(
            "markers-success-s1",
            Assert.IsType<InvestigationResult>(fixtureOrder.Investigation.Result).MarkerSetId);
        Assert.Null(liveOrder.SelectedOffer.FixtureOutcomeId);
        Assert.Null(Assert.IsType<InvestigationResult>(liveOrder.Investigation.Result).MarkerSetId);
        Assert.Equal(2, await verificationDatabase.DataSelections.CountAsync());
        Assert.Equal(2, await verificationDatabase.PurchaseOrders.CountAsync());
        Assert.Equal(2, await verificationDatabase.InvestigationResults.CountAsync());
        Assert.Empty(await verificationDatabase.InvestigationPerformanceEvidence.ToListAsync());
        Assert.Empty(await verificationDatabase.OperationalReviews.ToListAsync());
        Assert.Equal(8, await verificationDatabase.InvestigationEvents.CountAsync());
        Assert.Equal(1, await verificationDatabase.WorkerHeartbeats.CountAsync());
    }

    [OperationalMigrationPostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task MigrateAsync_DownToFixtureOnlyNullability_WhenLiveRowsExist_FailsWithoutSchemaOrDataLoss()
    {
        var options = CreateOptions();
        await using (var database = new DataSelectionDbContext(options))
        {
            await database.Database.EnsureDeletedAsync();
            await database.Database.MigrateAsync();
            database.DataSelections.Add(CreateLiveSelection());
            database.PurchaseOrders.Add(CreateSucceededLiveOrder());
            await database.SaveChangesAsync();

            var exception = await Assert.ThrowsAsync<PostgresException>(() =>
                database.GetService<IMigrator>().MigrateAsync(BaselineMigration));

            Assert.Contains(
                "Cannot restore fixture-only NOT NULL constraints after live rows exist.",
                exception.MessageText,
                StringComparison.Ordinal);
        }

        await using var verificationDatabase = new DataSelectionDbContext(options);
        Assert.Equal(
            [BaselineMigration, NullableSourceFieldsMigration],
            await verificationDatabase.Database.GetAppliedMigrationsAsync());
        Assert.Equal(1, await verificationDatabase.PurchaseOrders.CountAsync());
        Assert.Equal(1, await verificationDatabase.InvestigationResults.CountAsync());
        Assert.True(await IsColumnNullableAsync(
            verificationDatabase,
            "purchase_orders",
            "selected_offer_fixture_outcome_id"));
        Assert.True(await IsColumnNullableAsync(
            verificationDatabase,
            "investigation_results",
            "MarkerSetId"));
    }

    [OperationalMigrationPostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task MigrateAsync_DownToFixtureOnlyNullability_WhenOnlyFixtureRowsExist_PreservesDataAndRestoresNotNull()
    {
        var options = CreateOptions();
        await using (var database = new DataSelectionDbContext(options))
        {
            await database.Database.EnsureDeletedAsync();
            await database.Database.MigrateAsync();
            database.DataSelections.Add(CreateFixtureSelection());
            database.PurchaseOrders.Add(CreateSucceededFixtureOrder());
            await database.SaveChangesAsync();

            await database.GetService<IMigrator>().MigrateAsync(BaselineMigration);
        }

        await using var verificationDatabase = new DataSelectionDbContext(options);
        var fixtureOrder = await verificationDatabase.PurchaseOrders
            .AsNoTracking()
            .Include(item => item.Investigation)
            .ThenInclude(investigation => investigation.Result)
            .SingleAsync();

        Assert.Equal([BaselineMigration], await verificationDatabase.Database.GetAppliedMigrationsAsync());
        Assert.Equal("success", fixtureOrder.SelectedOffer.FixtureOutcomeId);
        Assert.Equal(
            "markers-success-s1",
            Assert.IsType<InvestigationResult>(fixtureOrder.Investigation.Result).MarkerSetId);
        Assert.Equal(1, await verificationDatabase.DataSelections.CountAsync());
        Assert.Equal(1, await verificationDatabase.PurchaseOrders.CountAsync());
        Assert.Equal(1, await verificationDatabase.InvestigationResults.CountAsync());
        Assert.Equal(4, await verificationDatabase.InvestigationEvents.CountAsync());
        Assert.False(await IsColumnNullableAsync(
            verificationDatabase,
            "purchase_orders",
            "selected_offer_fixture_outcome_id"));
        Assert.False(await IsColumnNullableAsync(
            verificationDatabase,
            "investigation_results",
            "MarkerSetId"));
    }

    [OperationalMigrationPostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task MigrateAsync_DownWhenPerformanceEvidenceExists_RefusesToDiscardTheRecordedValues()
    {
        var options = CreateOptions();
        await using (var database = new DataSelectionDbContext(options))
        {
            await database.Database.EnsureDeletedAsync();
            await database.Database.MigrateAsync();
            database.DataSelections.Add(CreateLiveSelection());
            var liveOrder = CreateSucceededLiveOrder();
            liveOrder.Investigation.RecordPerformanceEvidence(InvestigationPerformanceEvidence.Create(new()
            {
                AcquisitionDuration = TimeSpan.FromMilliseconds(842),
                TotalJobDuration = TimeSpan.FromSeconds(2),
                TransferredOrProducedByteCount = 28668,
                MaximumPreviewWidthPixels = 256,
                MaximumPreviewHeightPixels = 256,
                MaximumPreviewBytes = 2 * 1024 * 1024,
                AcquisitionTimeout = TimeSpan.FromSeconds(90)
            }));
            database.PurchaseOrders.Add(liveOrder);
            await database.SaveChangesAsync();

            var exception = await Assert.ThrowsAsync<PostgresException>(() =>
                database.GetService<IMigrator>().MigrateAsync(NullableSourceFieldsMigration));

            Assert.Contains(
                "Cannot remove recorded performance evidence by down migration.",
                exception.MessageText,
                StringComparison.Ordinal);
        }

        await using var verificationDatabase = new DataSelectionDbContext(options);
        Assert.Equal(
            [BaselineMigration, NullableSourceFieldsMigration, PerformanceEvidenceMigration],
            await verificationDatabase.Database.GetAppliedMigrationsAsync());
        Assert.Equal(1, await verificationDatabase.InvestigationPerformanceEvidence.CountAsync());
        Assert.Equal(1, await verificationDatabase.PurchaseOrders.CountAsync());
    }

    [OperationalMigrationPostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task MigrateAsync_DownWhenOperationalLifecycleMeasurementsExist_RefusesToDiscardTheRecordedValues()
    {
        var options = CreateOptions();
        await using (var database = new DataSelectionDbContext(options))
        {
            await database.Database.EnsureDeletedAsync();
            await database.Database.MigrateAsync();
            database.DataSelections.Add(CreateLiveSelection());
            var liveOrder = CreateSucceededLiveOrder();
            liveOrder.Investigation.RecordPerformanceEvidence(InvestigationPerformanceEvidence.Create(new()
            {
                QueueAge = TimeSpan.FromMinutes(1),
                RetryCount = 0
            }));
            database.PurchaseOrders.Add(liveOrder);
            await database.SaveChangesAsync();

            var exception = await Assert.ThrowsAsync<PostgresException>(() =>
                database.GetService<IMigrator>().MigrateAsync(OperationalReviewsMigration));

            Assert.Contains(
                "Cannot remove recorded operational lifecycle measurements by down migration.",
                exception.MessageText,
                StringComparison.Ordinal);
        }

        await using var verificationDatabase = new DataSelectionDbContext(options);
        Assert.Equal(
            [BaselineMigration, NullableSourceFieldsMigration, PerformanceEvidenceMigration, OperationalReviewsMigration, OperationalLifecycleMeasurementsMigration],
            await verificationDatabase.Database.GetAppliedMigrationsAsync());
        var evidence = await verificationDatabase.InvestigationPerformanceEvidence.SingleAsync();
        Assert.Equal(TimeSpan.FromMinutes(1), evidence.QueueAge);
        Assert.Equal(0, evidence.RetryCount);
    }

    [OperationalMigrationPostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task MigrateAsync_DownWhenBoundedRetryStateExists_RefusesToDiscardTheRecordedValues()
    {
        var options = CreateOptions();
        await using (var database = new DataSelectionDbContext(options))
        {
            await database.Database.EnsureDeletedAsync();
            await database.Database.MigrateAsync();
            database.DataSelections.Add(CreateLiveSelection());
            database.PurchaseOrders.Add(CreateRetryScheduledLiveOrder());
            await database.SaveChangesAsync();

            var exception = await Assert.ThrowsAsync<PostgresException>(() =>
                database.GetService<IMigrator>().MigrateAsync(OperationalLifecycleMeasurementsMigration));

            Assert.Contains(
                "Cannot remove recorded bounded retry state by down migration.",
                exception.MessageText,
                StringComparison.Ordinal);
        }

        await using var verificationDatabase = new DataSelectionDbContext(options);
        Assert.Equal(
            [BaselineMigration, NullableSourceFieldsMigration, PerformanceEvidenceMigration, OperationalReviewsMigration, OperationalLifecycleMeasurementsMigration, BoundedLiveRetriesMigration],
            await verificationDatabase.Database.GetAppliedMigrationsAsync());
        var investigation = await verificationDatabase.Investigations.SingleAsync();
        Assert.Equal(1, investigation.RetryCount);
        Assert.NotNull(investigation.NextAttemptAtUtc);
    }

    [OperationalMigrationPostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task MigrateAsync_DownWhenOperationalReviewsExist_RefusesToDiscardTheRecordedValues()
    {
        var options = CreateOptions();
        await using (var database = new DataSelectionDbContext(options))
        {
            await database.Database.EnsureDeletedAsync();
            await database.Database.MigrateAsync();
            database.DataSelections.Add(CreateFixtureSelection());
            var order = CreateSucceededFixtureOrder();
            order.RecordOperationalReview(OperationalReview.Record(
                reviewerUserId: "analyst-a",
                reviewedAtUtc: new DateTimeOffset(2026, 11, 17, 12, 30, 0, TimeSpan.Zero),
                status: OperationalReviewStatus.Usable));
            database.PurchaseOrders.Add(order);
            await database.SaveChangesAsync();

            var exception = await Assert.ThrowsAsync<PostgresException>(() =>
                database.GetService<IMigrator>().MigrateAsync(PerformanceEvidenceMigration));

            Assert.Contains(
                "Cannot remove recorded operational reviews by down migration.",
                exception.MessageText,
                StringComparison.Ordinal);
        }

        await using var verificationDatabase = new DataSelectionDbContext(options);
        Assert.Equal(
            [BaselineMigration, NullableSourceFieldsMigration, PerformanceEvidenceMigration, OperationalReviewsMigration],
            await verificationDatabase.Database.GetAppliedMigrationsAsync());
        Assert.Equal(1, await verificationDatabase.OperationalReviews.CountAsync());
        Assert.Equal(1, await verificationDatabase.PurchaseOrders.CountAsync());
    }

    [OperationalMigrationPostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task MigrateAsync_DownToEmptyDatabase_FromAdoptableBaseline_FailsWithoutDroppingLegacyData()
    {
        var options = CreateOptions();
        await using (var database = new DataSelectionDbContext(options))
        {
            await database.Database.EnsureDeletedAsync();
            await database.GetService<IMigrator>().MigrateAsync(BaselineMigration);
            database.DataSelections.Add(CreateFixtureSelection());
            database.PurchaseOrders.Add(CreateSucceededFixtureOrder());
            await database.SaveChangesAsync();

            var exception = await Assert.ThrowsAsync<PostgresException>(() =>
                database.GetService<IMigrator>().MigrateAsync(Migration.InitialDatabase));

            Assert.Contains(
                "The adopted operational baseline cannot be removed by down migration.",
                exception.MessageText,
                StringComparison.Ordinal);
        }

        await using var verificationDatabase = new DataSelectionDbContext(options);
        Assert.Equal([BaselineMigration], await verificationDatabase.Database.GetAppliedMigrationsAsync());
        Assert.Equal(1, await verificationDatabase.DataSelections.CountAsync());
        Assert.Equal(1, await verificationDatabase.PurchaseOrders.CountAsync());
        Assert.Equal(1, await verificationDatabase.InvestigationResults.CountAsync());
        Assert.Equal(4, await verificationDatabase.InvestigationEvents.CountAsync());
    }

    private static DbContextOptions<DataSelectionDbContext> CreateOptions() =>
        DataSelectionDbContextOptions.CreateForPostgres(
            OperationalMigrationTestProfile.GetRequiredConnectionString());

    private static PersistedDataSelection CreateLiveSelection() => new()
    {
        Id = TestIds.Selection,
        OwnerUserId = "buyer-a",
        OrganisationId = "org-alpha",
        SourceMode = "live",
        StartDate = new DateOnly(2024, 9, 9),
        EndDate = new DateOnly(2024, 10, 9),
        RequestedCollections = ["sentinel-1"],
        AreaOfInterest = new GeometryFactory(new PrecisionModel(), srid: 4326).CreatePolygon(
        [
            new Coordinate(10, 56),
            new Coordinate(10.01, 56),
            new Coordinate(10.01, 56.01),
            new Coordinate(10, 56.01),
            new Coordinate(10, 56)
        ])
    };

    private static PersistedDataSelection CreateFixtureSelection() => new()
    {
        Id = TestIds.FixtureSelection,
        OwnerUserId = "buyer-a",
        OrganisationId = "org-alpha",
        SourceMode = "fixture",
        StartDate = new DateOnly(2024, 9, 9),
        EndDate = new DateOnly(2024, 10, 9),
        RequestedCollections = ["sentinel-1"],
        AreaOfInterest = new GeometryFactory(new PrecisionModel(), srid: 4326).CreatePolygon(
        [
            new Coordinate(10, 56),
            new Coordinate(10.01, 56),
            new Coordinate(10.01, 56.01),
            new Coordinate(10, 56.01),
            new Coordinate(10, 56)
        ])
    };

    private static PurchaseOrder CreateSucceededLiveOrder()
    {
        var acquiredAtUtc = new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero);
        var order = PurchaseOrder.Create(
            id: TestIds.Order,
            confirmation: new CheckoutConfirmation(
                TestIds.Confirmation,
                TestIds.Selection,
                "s1-offer-001"),
            ownerUserId: "buyer-a",
            organisationId: "org-alpha",
            selectedOffer: new SelectedOfferSnapshot(
                SourceMode: "live",
                OfferId: "s1-offer-001",
                Collection: "sentinel-1",
                AcquiredAtUtc: acquiredAtUtc,
                SourceIdentifier: "S1A_IW_GRDH_1SDV_20240917T054321",
                SpatialContext: new OfferSpatialContext(10, 56, 10.01, 56.01),
                SimulatedQuote: new SimulatedQuote(
                    "DKK",
                    1250m,
                    "Simulated quote — no payment is taken"),
                FixtureOutcomeId: null),
            investigationId: TestIds.Investigation,
            correlationId: TestIds.Correlation,
            timeProvider: new FixedTimeProvider(new DateTimeOffset(2026, 11, 16, 10, 0, 0, TimeSpan.Zero)));
        order.Investigation.StartAcquiring(
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 16, 10, 0, 1, TimeSpan.Zero)));
        order.Investigation.StartProcessing(
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 16, 10, 0, 2, TimeSpan.Zero)));
        order.Investigation.CompleteSucceeded(
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 16, 10, 0, 3, TimeSpan.Zero)),
            InvestigationResult.CreateLive(
                $"cdse-preview-{new string('a', 64)}",
                "S1A_IW_GRDH_1SDV_20240917T054321",
                acquiredAtUtc,
                $"preview://v1/{new string('b', 64)}.png"));
        return order;
    }

    private static PurchaseOrder CreateSucceededFixtureOrder()
    {
        var acquiredAtUtc = new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero);
        var order = PurchaseOrder.Create(
            id: TestIds.FixtureOrder,
            confirmation: new CheckoutConfirmation(
                TestIds.FixtureConfirmation,
                TestIds.FixtureSelection,
                "fixture-offer-001"),
            ownerUserId: "buyer-a",
            organisationId: "org-alpha",
            selectedOffer: new SelectedOfferSnapshot(
                SourceMode: "fixture",
                OfferId: "fixture-offer-001",
                Collection: "sentinel-1",
                AcquiredAtUtc: acquiredAtUtc,
                SourceIdentifier: "fixture-s1-source",
                SpatialContext: new OfferSpatialContext(10, 56, 10.01, 56.01),
                SimulatedQuote: new SimulatedQuote(
                    "DKK",
                    1250m,
                    "Simulated quote — no payment is taken"),
                FixtureOutcomeId: "success"),
            investigationId: TestIds.FixtureInvestigation,
            correlationId: TestIds.FixtureCorrelation,
            timeProvider: new FixedTimeProvider(new DateTimeOffset(2026, 11, 16, 9, 0, 0, TimeSpan.Zero)));
        order.Investigation.StartAcquiring(
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 16, 9, 0, 1, TimeSpan.Zero)));
        order.Investigation.StartProcessing(
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 16, 9, 0, 2, TimeSpan.Zero)));
        order.Investigation.CompleteSucceeded(
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 16, 9, 0, 3, TimeSpan.Zero)),
            InvestigationResult.Create(
                resultId: "fixture-result-001",
                sourceMode: "fixture",
                sourceIdentifier: "fixture-s1-source",
                acquiredAtUtc,
                previewReference: "fixture-preview://success-s1",
                processingSummary: "Fixture processing completed.",
                markerSetId: "markers-success-s1"));
        return order;
    }

    private static PurchaseOrder CreateRetryScheduledLiveOrder()
    {
        var order = PurchaseOrder.Create(
            id: TestIds.Order,
            confirmation: new CheckoutConfirmation(
                TestIds.Confirmation,
                TestIds.Selection,
                "s1-offer-001"),
            ownerUserId: "buyer-a",
            organisationId: "org-alpha",
            selectedOffer: new SelectedOfferSnapshot(
                SourceMode: "live",
                OfferId: "s1-offer-001",
                Collection: "sentinel-1",
                AcquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
                SourceIdentifier: "S1A_IW_GRDH_1SDV_20240917T054321",
                SpatialContext: new OfferSpatialContext(10, 56, 10.01, 56.01),
                SimulatedQuote: new SimulatedQuote(
                    "DKK",
                    1250m,
                    "Simulated quote — no payment is taken"),
                FixtureOutcomeId: null),
            investigationId: TestIds.Investigation,
            correlationId: TestIds.Correlation,
            timeProvider: new FixedTimeProvider(new DateTimeOffset(2026, 11, 17, 10, 0, 0, TimeSpan.Zero)));
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 17, 10, 0, 1, TimeSpan.Zero);
        order.Investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        order.Investigation.ScheduleRetry(
            new FixedTimeProvider(acquiringAtUtc),
            failureCategory: "timeout",
            safeMessageCode: "source_request_timed_out",
            retryDelay: TimeSpan.FromSeconds(30));
        return order;
    }

    private static async Task<bool> IsColumnNullableAsync(
        DataSelectionDbContext database,
        string tableName,
        string columnName)
    {
        await using var command = database.Database.GetDbConnection().CreateCommand();
        command.CommandText =
            """
            SELECT is_nullable
            FROM information_schema.columns
            WHERE table_schema = 'public'
              AND table_name = @table_name
              AND column_name = @column_name;
            """;
        var tableParameter = command.CreateParameter();
        tableParameter.ParameterName = "table_name";
        tableParameter.Value = tableName;
        command.Parameters.Add(tableParameter);
        var columnParameter = command.CreateParameter();
        columnParameter.ParameterName = "column_name";
        columnParameter.Value = columnName;
        command.Parameters.Add(columnParameter);

        if (command.Connection!.State != System.Data.ConnectionState.Open)
        {
            await command.Connection.OpenAsync();
        }

        return string.Equals(
            Assert.IsType<string>(await command.ExecuteScalarAsync()),
            "YES",
            StringComparison.Ordinal);
    }

    private static class TestIds
    {
        public static readonly Guid Selection = Guid.Parse("c9b6df0e-65c6-44d2-9b64-047d6d9c2464");
        public static readonly Guid Order = Guid.Parse("8bf19c24-6c73-489b-a8aa-086c128da0bd");
        public static readonly Guid Confirmation = Guid.Parse("2c7c2fa8-d9b7-44bd-a210-f0ae198124e7");
        public static readonly Guid Investigation = Guid.Parse("e52fb684-5ae7-444f-835b-75a8fd372479");
        public static readonly Guid Correlation = Guid.Parse("8310b614-29cb-499c-afc8-6366404dce15");
        public static readonly Guid FixtureSelection = Guid.Parse("03c298df-30ef-455e-a46d-810b790dca6c");
        public static readonly Guid FixtureOrder = Guid.Parse("e34d2142-cb72-4543-bd45-ffb2a1e14f4c");
        public static readonly Guid FixtureConfirmation = Guid.Parse("322fd97f-ad75-4300-9ae1-bf46f595fb2d");
        public static readonly Guid FixtureInvestigation = Guid.Parse("b121cc39-3aab-4164-8ca4-76a2195a3841");
        public static readonly Guid FixtureCorrelation = Guid.Parse("836978f3-11ba-45e8-9602-4f9477189301");
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
