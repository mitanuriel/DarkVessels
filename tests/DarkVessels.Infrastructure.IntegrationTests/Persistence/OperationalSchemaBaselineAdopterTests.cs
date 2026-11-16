using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Infrastructure.IntegrationTests.Persistence;

[Collection("PostGIS")]
public sealed class OperationalSchemaBaselineAdopterTests
{
    [Fact]
    public void BaselineDefinition_DescribesTheSixPreMigrationOperationalTables()
    {
        using var database = CreateDatabase();

        var definition = OperationalSchemaBaselineDefinition.Create(database);
        var baseline = definition.Schema;

        Assert.Equal("10.0.13", definition.ProductVersion);
        Assert.Equal(
            [
                "data_selections",
                "investigation_events",
                "investigation_results",
                "investigations",
                "purchase_orders",
                "worker_heartbeats"
            ],
            baseline.Elements
                .Where(element => element.Kind == "table")
                .Select(element => element.Name));
        AssertElement(
            baseline,
            "table",
            "worker_heartbeats",
            "ordinary|persistence:permanent|rls:false|force-rls:false");
        AssertElement(
            baseline,
            "column",
            "purchase_orders.selected_offer_fixture_outcome_id",
            "character varying(128)|not-null|default:-|identity:-|generated:-");
        AssertElement(
            baseline,
            "column",
            "investigation_results.MarkerSetId",
            "character varying(128)|not-null|default:-|identity:-|generated:-");
        AssertElement(
            baseline,
            "column",
            "investigations.State",
            "integer|not-null|default:-|identity:-|generated:-");
        AssertElement(
            baseline,
            "column",
            "investigation_events.State",
            "character varying(32)|not-null|default:-|identity:-|generated:-");
        AssertElement(
            baseline,
            "key",
            "purchase_orders.PK_purchase_orders",
            "primary|Id|deferrable:false|deferred:false|validated:true");
        AssertElement(
            baseline,
            "index",
            "purchase_orders.ux_purchase_orders_checkout_confirmation_id",
            "unique|CheckoutConfirmationId|predicate:-|method:btree|valid:true|ready:true");
        AssertElement(
            baseline,
            "foreign-key",
            "purchase_orders.fk_purchase_orders_data_selections_selection_id",
            "SelectionId|target-schema:<current>|target-table:data_selections|Id|" +
            "update:noaction|delete:restrict|match:simple|deferrable:false|" +
            "deferred:false|validated:true");
        Assert.Equal(6, baseline.Elements.Count(element => element.Kind == "index"));
        Assert.Equal(4, baseline.Elements.Count(element => element.Kind == "foreign-key"));
    }

    [Fact]
    public async Task AdoptAsync_WhenExactLegacySchemaHasNoHistory_InsertsOnlyTheApprovedBaseline()
    {
        using var database = CreateDatabase();
        var expected = OperationalSchemaBaselineDefinition.Create(database).Schema;
        var session = new RecordingSession(
            expected,
            OperationalMigrationHistoryState.Missing);
        var adopter = new OperationalSchemaBaselineAdopter(
            database,
            new RecordingSessionFactory(session));

        var status = await adopter.AdoptAsync();

        Assert.Equal(OperationalSchemaBaselineAdoptionStatus.Adopted, status);
        var inserted = Assert.Single(session.InsertedEntries);
        Assert.Equal(OperationalSchemaBaselineAdopter.BaselineMigrationId, inserted.MigrationId);
        Assert.Equal("10.0.13", inserted.ProductVersion);
        Assert.True(session.Committed);
        Assert.Equal(
            ["read-schema", "read-history", "insert-history", "commit", "dispose"],
            session.Calls);
    }

    [Fact]
    public async Task AdoptAsync_WhenAnExactEmptyHistoryTableExists_InsertsTheApprovedBaseline()
    {
        using var database = CreateDatabase();
        var expected = OperationalSchemaBaselineDefinition.Create(database).Schema;
        var history = new OperationalMigrationHistoryState(
            true,
            OperationalSchemaBaselineDefinition.MigrationHistorySchema,
            Array.Empty<OperationalMigrationHistoryEntry>());
        var session = new RecordingSession(expected, history);
        var adopter = new OperationalSchemaBaselineAdopter(
            database,
            new RecordingSessionFactory(session));

        var status = await adopter.AdoptAsync();

        Assert.Equal(OperationalSchemaBaselineAdoptionStatus.Adopted, status);
        Assert.Single(session.InsertedEntries);
        Assert.True(session.Committed);
    }

    [Fact]
    public async Task AdoptAsync_WhenBaselineWasAlreadyAdopted_IsIdempotent()
    {
        using var database = CreateDatabase();
        var expected = OperationalSchemaBaselineDefinition.Create(database).Schema;
        var history = new OperationalMigrationHistoryState(
            true,
            OperationalSchemaBaselineDefinition.MigrationHistorySchema,
            [
                new OperationalMigrationHistoryEntry(
                    OperationalSchemaBaselineAdopter.BaselineMigrationId,
                    "10.0.13")
            ]);
        var session = new RecordingSession(expected, history);
        var adopter = new OperationalSchemaBaselineAdopter(
            database,
            new RecordingSessionFactory(session));

        var status = await adopter.AdoptAsync();

        Assert.Equal(OperationalSchemaBaselineAdoptionStatus.AlreadyAdopted, status);
        Assert.Empty(session.InsertedEntries);
        Assert.True(session.Committed);
        Assert.Equal(
            ["read-schema", "read-history", "commit", "dispose"],
            session.Calls);
    }

    [Theory]
    [InlineData("purchase_orders.selected_offer_fixture_outcome_id")]
    [InlineData("investigation_results.MarkerSetId")]
    public async Task AdoptAsync_WhenASourceSpecificColumnIsAlreadyNullable_FailsBeforeHistoryMutation(
        string columnName)
    {
        using var database = CreateDatabase();
        var expected = OperationalSchemaBaselineDefinition.Create(database).Schema;
        var drifted = ReplaceDefinition(
            expected,
            "column",
            columnName,
            expected.Elements.Single(element =>
                    element.Kind == "column" && element.Name == columnName)
                .Definition
                .Replace("|not-null|", "|nullable|", StringComparison.Ordinal));
        var session = new RecordingSession(
            drifted,
            OperationalMigrationHistoryState.Missing);
        var adopter = new OperationalSchemaBaselineAdopter(
            database,
            new RecordingSessionFactory(session));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => adopter.AdoptAsync());

        Assert.Contains($"changed column:{columnName}", exception.Message, StringComparison.Ordinal);
        Assert.Empty(session.InsertedEntries);
        Assert.False(session.Committed);
        Assert.Equal(["read-schema", "dispose"], session.Calls);
    }

    [Fact]
    public async Task AdoptAsync_WhenManagedSchemaHasMissingOrUnexpectedElements_FailsClosed()
    {
        using var database = CreateDatabase();
        var expected = OperationalSchemaBaselineDefinition.Create(database).Schema;
        var drifted = new OperationalSchemaSnapshot(
            expected.Elements
                .Where(element => !(
                    element.Kind == "table" &&
                    element.Name == "worker_heartbeats"))
                .Append(new OperationalSchemaElement(
                    "column",
                    "purchase_orders.UnapprovedColumn",
                    "text|nullable|default:-|identity:-|generated:-")));
        var session = new RecordingSession(
            drifted,
            OperationalMigrationHistoryState.Missing);
        var adopter = new OperationalSchemaBaselineAdopter(
            database,
            new RecordingSessionFactory(session));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => adopter.AdoptAsync());

        Assert.Contains("missing table:worker_heartbeats", exception.Message, StringComparison.Ordinal);
        Assert.Contains(
            "unexpected column:purchase_orders.UnapprovedColumn",
            exception.Message,
            StringComparison.Ordinal);
        Assert.Empty(session.InsertedEntries);
        Assert.False(session.Committed);
    }

    [Theory]
    [InlineData(
        "key",
        "purchase_orders.PK_purchase_orders",
        "validated:true",
        "validated:false")]
    [InlineData(
        "index",
        "purchase_orders.ux_purchase_orders_checkout_confirmation_id",
        "valid:true",
        "valid:false")]
    [InlineData(
        "foreign-key",
        "purchase_orders.fk_purchase_orders_data_selections_selection_id",
        "target-schema:<current>",
        "target-schema:unexpected")]
    public async Task AdoptAsync_WhenCriticalConstraintOrIndexMetadataHasDrifted_FailsClosed(
        string kind,
        string name,
        string expectedPart,
        string replacementPart)
    {
        using var database = CreateDatabase();
        var expected = OperationalSchemaBaselineDefinition.Create(database).Schema;
        var element = expected.Elements.Single(candidate =>
            candidate.Kind == kind && candidate.Name == name);
        var drifted = ReplaceDefinition(
            expected,
            kind,
            name,
            element.Definition.Replace(
                expectedPart,
                replacementPart,
                StringComparison.Ordinal));
        var session = new RecordingSession(
            drifted,
            OperationalMigrationHistoryState.Missing);
        var adopter = new OperationalSchemaBaselineAdopter(
            database,
            new RecordingSessionFactory(session));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => adopter.AdoptAsync());

        Assert.Contains($"changed {kind}:{name}", exception.Message, StringComparison.Ordinal);
        Assert.Empty(session.InsertedEntries);
        Assert.False(session.Committed);
    }

    [Fact]
    public async Task AdoptAsync_WhenExistingHistoryIsNotTheExactBaseline_FailsWithoutMutation()
    {
        using var database = CreateDatabase();
        var expected = OperationalSchemaBaselineDefinition.Create(database).Schema;
        var history = new OperationalMigrationHistoryState(
            true,
            OperationalSchemaBaselineDefinition.MigrationHistorySchema,
            [new OperationalMigrationHistoryEntry("20260101000000_Unknown", "10.0.13")]);
        var session = new RecordingSession(expected, history);
        var adopter = new OperationalSchemaBaselineAdopter(
            database,
            new RecordingSessionFactory(session));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => adopter.AdoptAsync());

        Assert.Contains("does not contain exactly", exception.Message, StringComparison.Ordinal);
        Assert.Empty(session.InsertedEntries);
        Assert.False(session.Committed);
        Assert.Equal(["read-schema", "read-history", "dispose"], session.Calls);
    }

    [Fact]
    public async Task AdoptAsync_WhenExistingHistoryTableSchemaHasDrifted_FailsWithoutMutation()
    {
        using var database = CreateDatabase();
        var expected = OperationalSchemaBaselineDefinition.Create(database).Schema;
        var driftedHistorySchema = ReplaceDefinition(
            OperationalSchemaBaselineDefinition.MigrationHistorySchema,
            "column",
            "__EFMigrationsHistory.ProductVersion",
            "text|not-null|default:-|identity:-|generated:-");
        var history = new OperationalMigrationHistoryState(
            true,
            driftedHistorySchema,
            Array.Empty<OperationalMigrationHistoryEntry>());
        var session = new RecordingSession(expected, history);
        var adopter = new OperationalSchemaBaselineAdopter(
            database,
            new RecordingSessionFactory(session));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => adopter.AdoptAsync());

        Assert.Contains(
            "changed column:__EFMigrationsHistory.ProductVersion",
            exception.Message,
            StringComparison.Ordinal);
        Assert.Empty(session.InsertedEntries);
        Assert.False(session.Committed);
    }

    [OperationalMigrationPostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task AdoptAsync_WhenIsolatedDatabaseHasExactLegacySchema_CreatesTheBaselineHistory()
    {
        await using var database = CreateDatabase(
            OperationalMigrationTestProfile.GetRequiredConnectionString());
        await database.Database.EnsureDeletedAsync();
        await FrozenLegacyOperationalSchema.CreateAsync(database);
        var adopter = new OperationalSchemaBaselineAdopter(database);

        var firstStatus = await adopter.AdoptAsync();
        var secondStatus = await adopter.AdoptAsync();

        Assert.Equal(OperationalSchemaBaselineAdoptionStatus.Adopted, firstStatus);
        Assert.Equal(OperationalSchemaBaselineAdoptionStatus.AlreadyAdopted, secondStatus);
        Assert.Equal(
            [OperationalSchemaBaselineAdopter.BaselineMigrationId],
            await database.Database.GetAppliedMigrationsAsync());
    }

    [OperationalMigrationPostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task AdoptAsync_WhenIsolatedLegacyColumnHasDrifted_DoesNotCreateHistory()
    {
        await using var database = CreateDatabase(
            OperationalMigrationTestProfile.GetRequiredConnectionString());
        await database.Database.EnsureDeletedAsync();
        await FrozenLegacyOperationalSchema.CreateAsync(database);
        await database.Database.ExecuteSqlRawAsync(
            """
            ALTER TABLE purchase_orders
                ALTER COLUMN selected_offer_fixture_outcome_id DROP NOT NULL;
            """);
        var adopter = new OperationalSchemaBaselineAdopter(database);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => adopter.AdoptAsync());

        Assert.Contains(
            "changed column:purchase_orders.selected_offer_fixture_outcome_id",
            exception.Message,
            StringComparison.Ordinal);
        Assert.False(await HistoryTableExistsAsync(database));
    }

    [OperationalMigrationPostGisFact]
    [Trait("Category", "PostGIS")]
    public Task AdoptAsync_WhenLegacyTableIsUnlogged_DoesNotCreateHistory() =>
        AssertLegacyTableDriftRejectedAsync(
            "ALTER TABLE worker_heartbeats SET UNLOGGED;");

    [OperationalMigrationPostGisFact]
    [Trait("Category", "PostGIS")]
    public Task AdoptAsync_WhenLegacyTableHasRowLevelSecurity_DoesNotCreateHistory() =>
        AssertLegacyTableDriftRejectedAsync(
            "ALTER TABLE worker_heartbeats ENABLE ROW LEVEL SECURITY;");

    [OperationalMigrationPostGisFact]
    [Trait("Category", "PostGIS")]
    public Task AdoptAsync_WhenLegacyTableForcesRowLevelSecurity_DoesNotCreateHistory() =>
        AssertLegacyTableDriftRejectedAsync(
            "ALTER TABLE worker_heartbeats FORCE ROW LEVEL SECURITY;");

    private static async Task AssertLegacyTableDriftRejectedAsync(string driftSql)
    {
        await using var database = CreateDatabase(
            OperationalMigrationTestProfile.GetRequiredConnectionString());
        await database.Database.EnsureDeletedAsync();
        await FrozenLegacyOperationalSchema.CreateAsync(database);
        await database.Database.ExecuteSqlRawAsync(driftSql);
        var adopter = new OperationalSchemaBaselineAdopter(database);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => adopter.AdoptAsync());

        Assert.Contains(
            "changed table:worker_heartbeats",
            exception.Message,
            StringComparison.Ordinal);
        Assert.False(await HistoryTableExistsAsync(database));
    }

    private static DataSelectionDbContext CreateDatabase() => new(
        DataSelectionDbContextOptions.CreateForPostgres(
            "Host=127.0.0.1;Port=1;Database=not_used;Username=not_used;Password=not_used"));

    private static DataSelectionDbContext CreateDatabase(string connectionString) => new(
        DataSelectionDbContextOptions.CreateForPostgres(connectionString));

    private static async Task<bool> HistoryTableExistsAsync(DataSelectionDbContext database)
    {
        await using var command = database.Database.GetDbConnection().CreateCommand();
        command.CommandText =
            "SELECT to_regclass(current_schema() || '.\"__EFMigrationsHistory\"') IS NOT NULL;";
        if (command.Connection!.State != System.Data.ConnectionState.Open)
        {
            await command.Connection.OpenAsync();
        }

        return Assert.IsType<bool>(await command.ExecuteScalarAsync());
    }

    private static OperationalSchemaSnapshot ReplaceDefinition(
        OperationalSchemaSnapshot source,
        string kind,
        string name,
        string replacementDefinition) => new(source.Elements.Select(element =>
            element.Kind == kind && element.Name == name
                ? element with { Definition = replacementDefinition }
                : element));

    private static void AssertElement(
        OperationalSchemaSnapshot snapshot,
        string kind,
        string name,
        string expectedDefinition)
    {
        var element = Assert.Single(snapshot.Elements, element =>
            element.Kind == kind && element.Name == name);
        Assert.Equal(expectedDefinition, element.Definition);
    }

    private sealed class RecordingSessionFactory(RecordingSession session)
        : IOperationalSchemaBaselineSessionFactory
    {
        public Task<IOperationalSchemaBaselineSession> OpenAsync(
            DataSelectionDbContext database,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(database);
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IOperationalSchemaBaselineSession>(session);
        }
    }

    private sealed class RecordingSession(
        OperationalSchemaSnapshot managedSchema,
        OperationalMigrationHistoryState history)
        : IOperationalSchemaBaselineSession
    {
        public List<string> Calls { get; } = [];

        public List<OperationalMigrationHistoryEntry> InsertedEntries { get; } = [];

        public bool Committed { get; private set; }

        public Task<OperationalSchemaSnapshot> ReadManagedSchemaAsync(
            IReadOnlySet<string> managedTableNames,
            CancellationToken cancellationToken)
        {
            Calls.Add("read-schema");
            Assert.Equal(
                OperationalSchemaBaselineDefinition.ManagedTableNames.Order(StringComparer.Ordinal),
                managedTableNames.Order(StringComparer.Ordinal));
            return Task.FromResult(managedSchema);
        }

        public Task<OperationalMigrationHistoryState> ReadMigrationHistoryAsync(
            CancellationToken cancellationToken)
        {
            Calls.Add("read-history");
            return Task.FromResult(history);
        }

        public Task InsertBaselineHistoryAsync(
            string migrationId,
            string productVersion,
            CancellationToken cancellationToken)
        {
            Calls.Add("insert-history");
            InsertedEntries.Add(new OperationalMigrationHistoryEntry(migrationId, productVersion));
            return Task.CompletedTask;
        }

        public Task CommitAsync(CancellationToken cancellationToken)
        {
            Calls.Add("commit");
            Committed = true;
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync()
        {
            Calls.Add("dispose");
            return ValueTask.CompletedTask;
        }
    }
}
