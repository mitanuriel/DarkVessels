using System.Collections.Frozen;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DarkVessels.Infrastructure.Persistence;

/// <summary>
/// Explicitly adopts the known pre-migration operational schema as the first
/// EF migration baseline. This boundary is deliberately not registered in an
/// application composition root and never runs implicitly.
/// </summary>
public sealed class OperationalSchemaBaselineAdopter
{
    public const string BaselineMigrationId = "20261116143713_InitialOperationalSchemaBaseline";

    private readonly DataSelectionDbContext _database;
    private readonly IOperationalSchemaBaselineSessionFactory _sessionFactory;
    private readonly OperationalSchemaSnapshot _expectedSchema;
    private readonly string _productVersion;

    public OperationalSchemaBaselineAdopter(DataSelectionDbContext database)
        : this(database, new PostgresOperationalSchemaBaselineSessionFactory())
    {
    }

    public OperationalSchemaBaselineAdopter(
        DataSelectionDbContext database,
        IOperationalSchemaBaselineSessionFactory sessionFactory)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(sessionFactory);

        _database = database;
        _sessionFactory = sessionFactory;
        var baseline = OperationalSchemaBaselineDefinition.Create(database);
        _expectedSchema = baseline.Schema;
        _productVersion = baseline.ProductVersion;
    }

    public async Task<OperationalSchemaBaselineAdoptionStatus> AdoptAsync(
        CancellationToken cancellationToken = default)
    {
        await using var session = await _sessionFactory.OpenAsync(_database, cancellationToken);

        var actualSchema = await session.ReadManagedSchemaAsync(
            OperationalSchemaBaselineDefinition.ManagedTableNames,
            cancellationToken);
        OperationalSchemaBaselineVerifier.EnsureExactMatch(
            _expectedSchema,
            actualSchema,
            "operational schema");

        var history = await session.ReadMigrationHistoryAsync(cancellationToken);
        if (history.Exists)
        {
            OperationalSchemaBaselineVerifier.EnsureExactMatch(
                OperationalSchemaBaselineDefinition.MigrationHistorySchema,
                history.Schema
                    ?? throw new InvalidOperationException(
                        "The EF migration history table exists but its schema could not be inspected."),
                "EF migration history schema");
        }

        var adoptionRequired = OperationalSchemaBaselineVerifier.RequiresHistoryAdoption(
            history.Entries,
            BaselineMigrationId,
            _productVersion);
        if (adoptionRequired)
        {
            await session.InsertBaselineHistoryAsync(
                BaselineMigrationId,
                _productVersion,
                cancellationToken);
        }

        await session.CommitAsync(cancellationToken);
        return adoptionRequired
            ? OperationalSchemaBaselineAdoptionStatus.Adopted
            : OperationalSchemaBaselineAdoptionStatus.AlreadyAdopted;
    }
}

public enum OperationalSchemaBaselineAdoptionStatus
{
    Adopted,
    AlreadyAdopted
}

public interface IOperationalSchemaBaselineSessionFactory
{
    Task<IOperationalSchemaBaselineSession> OpenAsync(
        DataSelectionDbContext database,
        CancellationToken cancellationToken);
}

public interface IOperationalSchemaBaselineSession : IAsyncDisposable
{
    Task<OperationalSchemaSnapshot> ReadManagedSchemaAsync(
        IReadOnlySet<string> managedTableNames,
        CancellationToken cancellationToken);

    Task<OperationalMigrationHistoryState> ReadMigrationHistoryAsync(
        CancellationToken cancellationToken);

    Task InsertBaselineHistoryAsync(
        string migrationId,
        string productVersion,
        CancellationToken cancellationToken);

    Task CommitAsync(CancellationToken cancellationToken);
}

public sealed record OperationalSchemaElement(
    string Kind,
    string Name,
    string Definition);

public sealed record OperationalSchemaBaseline(
    OperationalSchemaSnapshot Schema,
    string ProductVersion);

public sealed class OperationalSchemaSnapshot
{
    public OperationalSchemaSnapshot(IEnumerable<OperationalSchemaElement> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);

        Elements = Array.AsReadOnly(elements
            .OrderBy(element => element.Kind, StringComparer.Ordinal)
            .ThenBy(element => element.Name, StringComparer.Ordinal)
            .ToArray());

        var duplicate = Elements
            .GroupBy(element => (element.Kind, element.Name))
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
        {
            throw new ArgumentException(
                $"Schema element '{duplicate.Key.Kind}:{duplicate.Key.Name}' is duplicated.",
                nameof(elements));
        }
    }

    public IReadOnlyList<OperationalSchemaElement> Elements { get; }
}

public sealed record OperationalMigrationHistoryEntry(
    string MigrationId,
    string ProductVersion);

public sealed record OperationalMigrationHistoryState(
    bool Exists,
    OperationalSchemaSnapshot? Schema,
    IReadOnlyList<OperationalMigrationHistoryEntry> Entries)
{
    public static OperationalMigrationHistoryState Missing { get; } = new(
        false,
        null,
        Array.Empty<OperationalMigrationHistoryEntry>());
}

public static class OperationalSchemaBaselineDefinition
{
    private static readonly FrozenSet<string> ManagedTables = new[]
    {
        "data_selections",
        "investigation_events",
        "investigation_results",
        "investigations",
        "purchase_orders",
        "worker_heartbeats"
    }.ToFrozenSet(StringComparer.Ordinal);

    public static IReadOnlySet<string> ManagedTableNames { get; } = ManagedTables;

    public static OperationalSchemaSnapshot MigrationHistorySchema { get; } = new(
    [
        new(
            "table",
            "__EFMigrationsHistory",
            "ordinary|persistence:permanent|rls:false|force-rls:false"),
        new(
            "column",
            "__EFMigrationsHistory.MigrationId",
            "character varying(150)|not-null|default:-|identity:-|generated:-"),
        new(
            "column",
            "__EFMigrationsHistory.ProductVersion",
            "character varying(32)|not-null|default:-|identity:-|generated:-"),
        new(
            "key",
            "__EFMigrationsHistory.PK___EFMigrationsHistory",
            "primary|MigrationId|deferrable:false|deferred:false|validated:true")
    ]);

    public static OperationalSchemaBaseline Create(DataSelectionDbContext database)
    {
        ArgumentNullException.ThrowIfNull(database);

        var migrationsAssembly = database.GetService<IMigrationsAssembly>();
        if (!migrationsAssembly.Migrations.TryGetValue(
                OperationalSchemaBaselineAdopter.BaselineMigrationId,
                out var baselineMigrationType))
        {
            throw new InvalidOperationException(
                $"The immutable baseline migration '{OperationalSchemaBaselineAdopter.BaselineMigrationId}' " +
                "could not be resolved.");
        }

        var activeProvider = database.Database.ProviderName
            ?? throw new InvalidOperationException(
                "The operational database provider could not be resolved.");
        var baselineModel = migrationsAssembly
            .CreateMigration(baselineMigrationType, activeProvider)
            .TargetModel;
        var productVersion = baselineModel.FindAnnotation("ProductVersion")?.Value as string;
        if (string.IsNullOrWhiteSpace(productVersion))
        {
            throw new InvalidOperationException(
                "The immutable baseline migration has no EF product-version annotation.");
        }

        var initializedBaselineModel = database
            .GetService<IModelRuntimeInitializer>()
            .Initialize(baselineModel, designTime: true, validationLogger: null);
        return new OperationalSchemaBaseline(
            CreateSchemaSnapshot(initializedBaselineModel),
            productVersion);
    }

    private static OperationalSchemaSnapshot CreateSchemaSnapshot(IModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        var relationalModel = model.GetRelationalModel();
        var tables = relationalModel.Tables
            .Where(table => ManagedTables.Contains(table.Name))
            .ToArray();
        var actualTableNames = tables
            .Select(table => table.Name)
            .ToHashSet(StringComparer.Ordinal);
        if (!actualTableNames.SetEquals(ManagedTables))
        {
            throw new InvalidOperationException(
                "The current EF model does not contain exactly the six managed operational tables.");
        }

        var elements = new List<OperationalSchemaElement>();
        foreach (var table in tables)
        {
            elements.Add(new OperationalSchemaElement(
                "table",
                table.Name,
                "ordinary|persistence:permanent|rls:false|force-rls:false"));

            foreach (var column in table.Columns)
            {
                elements.Add(new OperationalSchemaElement(
                    "column",
                    $"{table.Name}.{column.Name}",
                    $"{NormalizeStoreType(column.StoreType)}|" +
                    $"{(column.IsNullable ? "nullable" : "not-null")}|" +
                    "default:-|identity:-|generated:-"));
            }

            foreach (var constraint in table.UniqueConstraints)
            {
                var constraintKind = ReferenceEquals(table.PrimaryKey, constraint)
                    ? "primary"
                    : "unique";
                elements.Add(new OperationalSchemaElement(
                    "key",
                    $"{table.Name}.{constraint.Name}",
                    $"{constraintKind}|{JoinColumnNames(constraint.Columns)}|" +
                    "deferrable:false|deferred:false|validated:true"));
            }

            foreach (var index in table.Indexes)
            {
                elements.Add(new OperationalSchemaElement(
                    "index",
                    $"{table.Name}.{index.Name}",
                    $"{(index.IsUnique ? "unique" : "non-unique")}|" +
                    $"{JoinColumnNames(index.Columns)}|" +
                    $"predicate:{NormalizeOptionalSql(index.Filter)}|" +
                    "method:btree|valid:true|ready:true"));
            }

            foreach (var foreignKey in table.ForeignKeyConstraints)
            {
                elements.Add(new OperationalSchemaElement(
                    "foreign-key",
                    $"{table.Name}.{foreignKey.Name}",
                    $"{JoinColumnNames(foreignKey.Columns)}|" +
                    "target-schema:<current>|" +
                    $"target-table:{foreignKey.PrincipalTable.Name}|" +
                    $"{JoinColumnNames(foreignKey.PrincipalColumns)}|" +
                    "update:noaction|" +
                    $"delete:{foreignKey.OnDeleteAction.ToString().ToLowerInvariant()}|" +
                    "match:simple|deferrable:false|deferred:false|validated:true"));
            }
        }

        return new OperationalSchemaSnapshot(elements);
    }

    internal static string NormalizeStoreType(string storeType) =>
        string.Join(' ', storeType.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .ToLowerInvariant();

    internal static string NormalizeOptionalSql(string? sql) =>
        string.IsNullOrWhiteSpace(sql)
            ? "-"
            : string.Join(' ', sql.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string JoinColumnNames(IEnumerable<IColumn> columns) =>
        string.Join(',', columns.Select(column => column.Name));
}

public static class OperationalSchemaBaselineVerifier
{
    public static void EnsureExactMatch(
        OperationalSchemaSnapshot expected,
        OperationalSchemaSnapshot actual,
        string boundaryName)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(actual);
        ArgumentException.ThrowIfNullOrWhiteSpace(boundaryName);

        var expectedByKey = expected.Elements.ToDictionary(
            element => (element.Kind, element.Name));
        var actualByKey = actual.Elements.ToDictionary(
            element => (element.Kind, element.Name));

        var missing = expectedByKey.Keys
            .Except(actualByKey.Keys)
            .Select(key => $"{key.Kind}:{key.Name}");
        var unexpected = actualByKey.Keys
            .Except(expectedByKey.Keys)
            .Select(key => $"{key.Kind}:{key.Name}");
        var changed = expectedByKey.Keys
            .Intersect(actualByKey.Keys)
            .Where(key => !string.Equals(
                expectedByKey[key].Definition,
                actualByKey[key].Definition,
                StringComparison.Ordinal))
            .Select(key => $"{key.Kind}:{key.Name}");
        var differences = missing
            .Select(item => $"missing {item}")
            .Concat(unexpected.Select(item => $"unexpected {item}"))
            .Concat(changed.Select(item => $"changed {item}"))
            .Order(StringComparer.Ordinal)
            .Take(8)
            .ToArray();

        if (differences.Length > 0)
        {
            throw new InvalidOperationException(
                $"The {boundaryName} does not exactly match the approved baseline: " +
                string.Join("; ", differences) + ".");
        }
    }

    public static bool RequiresHistoryAdoption(
        IReadOnlyList<OperationalMigrationHistoryEntry> entries,
        string baselineMigrationId,
        string productVersion)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentException.ThrowIfNullOrWhiteSpace(baselineMigrationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(productVersion);

        if (entries.Count == 0)
        {
            return true;
        }

        if (entries.Count == 1 &&
            string.Equals(entries[0].MigrationId, baselineMigrationId, StringComparison.Ordinal) &&
            string.Equals(entries[0].ProductVersion, productVersion, StringComparison.Ordinal))
        {
            return false;
        }

        throw new InvalidOperationException(
            "The EF migration history is not empty and does not contain exactly the approved baseline entry.");
    }
}
