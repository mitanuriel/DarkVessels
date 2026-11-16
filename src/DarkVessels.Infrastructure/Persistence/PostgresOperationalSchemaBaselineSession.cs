using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DarkVessels.Infrastructure.Persistence;

internal sealed class PostgresOperationalSchemaBaselineSessionFactory
    : IOperationalSchemaBaselineSessionFactory
{
    public async Task<IOperationalSchemaBaselineSession> OpenAsync(
        DataSelectionDbContext database,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(database);

        if (database.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "Operational schema adoption requires a DbContext without an active transaction.");
        }

        var connection = database.Database.GetDbConnection();
        if (connection is not NpgsqlConnection)
        {
            throw new InvalidOperationException(
                "Operational schema adoption requires an explicit PostgreSQL connection.");
        }

        var closeConnection = connection.State != ConnectionState.Open;
        if (closeConnection)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            var transaction = await connection.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);
            var session = new PostgresOperationalSchemaBaselineSession(
                connection,
                transaction,
                closeConnection);
            try
            {
                await session.InitializeAsync(cancellationToken);
                return session;
            }
            catch
            {
                await session.DisposeAsync();
                throw;
            }
        }
        catch
        {
            if (closeConnection)
            {
                await connection.CloseAsync();
            }

            throw;
        }
    }
}

internal sealed class PostgresOperationalSchemaBaselineSession(
    DbConnection connection,
    DbTransaction transaction,
    bool closeConnection)
    : IOperationalSchemaBaselineSession
{
    private const long AdoptionAdvisoryLockKey = 20261116143713L;
    private const string HistoryTableName = "__EFMigrationsHistory";

    private string? _schemaName;
    private bool _committed;
    private bool _disposed;

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await ExecuteScalarAsync(
            "SELECT pg_advisory_xact_lock(@lock_key);",
            cancellationToken,
            ("lock_key", AdoptionAdvisoryLockKey));

        _schemaName = await ExecuteScalarAsync(
            "SELECT current_schema();",
            cancellationToken) as string;
        if (string.IsNullOrWhiteSpace(_schemaName))
        {
            throw new InvalidOperationException(
                "PostgreSQL did not resolve a current schema for operational schema adoption.");
        }
    }

    public Task<OperationalSchemaSnapshot> ReadManagedSchemaAsync(
        IReadOnlySet<string> managedTableNames,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(managedTableNames);
        return ReadLockedManagedSchemaAsync(managedTableNames, cancellationToken);
    }

    public async Task<OperationalMigrationHistoryState> ReadMigrationHistoryAsync(
        CancellationToken cancellationToken)
    {
        var historyNames = new HashSet<string>(StringComparer.Ordinal)
        {
            HistoryTableName
        };
        var schema = await ReadSchemaAsync(historyNames, cancellationToken);
        if (!schema.Elements.Any(element =>
                element.Kind == "table" &&
                element.Name == HistoryTableName))
        {
            return OperationalMigrationHistoryState.Missing;
        }

        var entries = new List<OperationalMigrationHistoryEntry>();
        await using var command = CreateCommand($"""
            SELECT "MigrationId", "ProductVersion"
            FROM {QuoteIdentifier(SchemaName)}.{QuoteIdentifier(HistoryTableName)}
            ORDER BY "MigrationId";
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            entries.Add(new OperationalMigrationHistoryEntry(
                reader.GetString(0),
                reader.GetString(1)));
        }

        return new OperationalMigrationHistoryState(true, schema, entries);
    }

    public async Task InsertBaselineHistoryAsync(
        string migrationId,
        string productVersion,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(migrationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(productVersion);

        await using (var createCommand = CreateCommand($"""
            CREATE TABLE IF NOT EXISTS {QuoteIdentifier(SchemaName)}.{QuoteIdentifier(HistoryTableName)} (
                "MigrationId" character varying(150) NOT NULL,
                "ProductVersion" character varying(32) NOT NULL,
                CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
            );
            """))
        {
            await createCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var insertCommand = CreateCommand($"""
            INSERT INTO {QuoteIdentifier(SchemaName)}.{QuoteIdentifier(HistoryTableName)}
                ("MigrationId", "ProductVersion")
            VALUES (@migration_id, @product_version);
            """);
        AddParameter(insertCommand, "migration_id", migrationId);
        AddParameter(insertCommand, "product_version", productVersion);
        await insertCommand.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        await transaction.CommitAsync(cancellationToken);
        _committed = true;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            if (!_committed)
            {
                await transaction.RollbackAsync();
            }
        }
        finally
        {
            await transaction.DisposeAsync();
            if (closeConnection)
            {
                await connection.CloseAsync();
            }
        }
    }

    private string SchemaName => _schemaName
        ?? throw new InvalidOperationException("The adoption session has not been initialized.");

    private async Task<OperationalSchemaSnapshot> ReadLockedManagedSchemaAsync(
        IReadOnlySet<string> tableNames,
        CancellationToken cancellationToken)
    {
        var qualifiedTables = tableNames
            .Order(StringComparer.Ordinal)
            .Select(tableName =>
                $"{QuoteIdentifier(SchemaName)}.{QuoteIdentifier(tableName)}");
        await using (var lockCommand = CreateCommand(
            $"LOCK TABLE {string.Join(", ", qualifiedTables)} IN ACCESS SHARE MODE;"))
        {
            await lockCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        return await ReadSchemaAsync(tableNames, cancellationToken);
    }

    private async Task<OperationalSchemaSnapshot> ReadSchemaAsync(
        IReadOnlySet<string> tableNames,
        CancellationToken cancellationToken)
    {
        ThrowIfDisposed();

        var elements = new List<OperationalSchemaElement>();
        await ReadTablesAndColumnsAsync(elements, tableNames, cancellationToken);
        await ReadKeysAndOtherConstraintsAsync(elements, tableNames, cancellationToken);
        await ReadIndexesAsync(elements, tableNames, cancellationToken);
        await ReadForeignKeysAsync(elements, tableNames, cancellationToken);
        return new OperationalSchemaSnapshot(elements);
    }

    private async Task ReadTablesAndColumnsAsync(
        ICollection<OperationalSchemaElement> elements,
        IReadOnlySet<string> tableNames,
        CancellationToken cancellationToken)
    {
        await using (var tableCommand = CreateCommand("""
            SELECT
                table_class.relname,
                table_class.relkind,
                table_class.relpersistence,
                table_class.relrowsecurity,
                table_class.relforcerowsecurity
            FROM pg_catalog.pg_class AS table_class
            INNER JOIN pg_catalog.pg_namespace AS table_namespace
                ON table_namespace.oid = table_class.relnamespace
            WHERE table_namespace.nspname = @schema_name
              AND table_class.relkind IN ('r', 'p')
            ORDER BY table_class.relname;
            """))
        {
            AddParameter(tableCommand, "schema_name", SchemaName);
            await using var reader = await tableCommand.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var tableName = reader.GetString(0);
                if (tableNames.Contains(tableName))
                {
                    var tableKind = reader.GetChar(1) == 'p' ? "partitioned" : "ordinary";
                    var persistence = reader.GetChar(2) switch
                    {
                        'p' => "permanent",
                        'u' => "unlogged",
                        't' => "temporary",
                        var value => throw new InvalidOperationException(
                            $"PostgreSQL returned unsupported table persistence '{value}'.")
                    };
                    var definition =
                        $"{tableKind}|persistence:{persistence}|" +
                        $"rls:{(reader.GetBoolean(3) ? "true" : "false")}|" +
                        $"force-rls:{(reader.GetBoolean(4) ? "true" : "false")}";
                    elements.Add(new OperationalSchemaElement("table", tableName, definition));
                }
            }
        }

        await using var columnCommand = CreateCommand("""
            SELECT
                table_class.relname,
                table_attribute.attname,
                pg_catalog.format_type(table_attribute.atttypid, table_attribute.atttypmod),
                table_attribute.attnotnull,
                pg_catalog.pg_get_expr(column_default.adbin, column_default.adrelid),
                table_attribute.attidentity,
                table_attribute.attgenerated
            FROM pg_catalog.pg_attribute AS table_attribute
            INNER JOIN pg_catalog.pg_class AS table_class
                ON table_class.oid = table_attribute.attrelid
            INNER JOIN pg_catalog.pg_namespace AS table_namespace
                ON table_namespace.oid = table_class.relnamespace
            LEFT JOIN pg_catalog.pg_attrdef AS column_default
                ON column_default.adrelid = table_attribute.attrelid
               AND column_default.adnum = table_attribute.attnum
            WHERE table_namespace.nspname = @schema_name
              AND table_class.relkind IN ('r', 'p')
              AND table_attribute.attnum > 0
              AND NOT table_attribute.attisdropped
            ORDER BY table_class.relname, table_attribute.attnum;
            """);
        AddParameter(columnCommand, "schema_name", SchemaName);
        await using var columnReader = await columnCommand.ExecuteReaderAsync(cancellationToken);
        while (await columnReader.ReadAsync(cancellationToken))
        {
            var tableName = columnReader.GetString(0);
            if (!tableNames.Contains(tableName))
            {
                continue;
            }

            var defaultSql = columnReader.IsDBNull(4)
                ? "-"
                : OperationalSchemaBaselineDefinition.NormalizeOptionalSql(columnReader.GetString(4));
            var identity = columnReader.GetChar(5) == '\0'
                ? "-"
                : columnReader.GetChar(5).ToString();
            var generated = columnReader.GetChar(6) == '\0'
                ? "-"
                : columnReader.GetChar(6).ToString();
            elements.Add(new OperationalSchemaElement(
                "column",
                $"{tableName}.{columnReader.GetString(1)}",
                $"{OperationalSchemaBaselineDefinition.NormalizeStoreType(columnReader.GetString(2))}|" +
                $"{(columnReader.GetBoolean(3) ? "not-null" : "nullable")}|" +
                $"default:{defaultSql}|identity:{identity}|generated:{generated}"));
        }
    }

    private async Task ReadKeysAndOtherConstraintsAsync(
        ICollection<OperationalSchemaElement> elements,
        IReadOnlySet<string> tableNames,
        CancellationToken cancellationToken)
    {
        await using var command = CreateCommand("""
            SELECT
                table_class.relname,
                table_constraint.conname,
                table_constraint.contype,
                table_attribute.attname,
                constraint_column.ordinality,
                pg_catalog.pg_get_constraintdef(table_constraint.oid, true),
                table_constraint.condeferrable,
                table_constraint.condeferred,
                table_constraint.convalidated
            FROM pg_catalog.pg_constraint AS table_constraint
            INNER JOIN pg_catalog.pg_class AS table_class
                ON table_class.oid = table_constraint.conrelid
            INNER JOIN pg_catalog.pg_namespace AS table_namespace
                ON table_namespace.oid = table_class.relnamespace
            LEFT JOIN LATERAL unnest(table_constraint.conkey)
                WITH ORDINALITY AS constraint_column(attnum, ordinality) ON true
            LEFT JOIN pg_catalog.pg_attribute AS table_attribute
                ON table_attribute.attrelid = table_class.oid
               AND table_attribute.attnum = constraint_column.attnum
            WHERE table_namespace.nspname = @schema_name
              AND table_constraint.contype <> 'f'
            ORDER BY table_class.relname, table_constraint.conname, constraint_column.ordinality;
            """);
        AddParameter(command, "schema_name", SchemaName);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var rows = new List<ConstraintRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var tableName = reader.GetString(0);
            if (tableNames.Contains(tableName))
            {
                rows.Add(new ConstraintRow(
                    tableName,
                    reader.GetString(1),
                    reader.GetChar(2),
                    reader.IsDBNull(3) ? null : reader.GetString(3),
                    reader.IsDBNull(4) ? null : reader.GetInt64(4),
                    reader.GetString(5),
                    reader.GetBoolean(6),
                    reader.GetBoolean(7),
                    reader.GetBoolean(8)));
            }
        }

        foreach (var constraint in rows.GroupBy(row => (row.TableName, row.ConstraintName, row.Type)))
        {
            var columns = string.Join(',', constraint
                .Where(row => row.Ordinal is not null)
                .OrderBy(row => row.Ordinal)
                .Select(row => row.ColumnName));
            var first = constraint.First();
            if (first.Type is 'p' or 'u')
            {
                elements.Add(new OperationalSchemaElement(
                    "key",
                    $"{first.TableName}.{first.ConstraintName}",
                    $"{(first.Type == 'p' ? "primary" : "unique")}|{columns}|" +
                    $"deferrable:{ToBoolean(first.IsDeferrable)}|" +
                    $"deferred:{ToBoolean(first.IsDeferred)}|" +
                    $"validated:{ToBoolean(first.IsValidated)}"));
            }
            else
            {
                elements.Add(new OperationalSchemaElement(
                    "constraint",
                    $"{first.TableName}.{first.ConstraintName}",
                    OperationalSchemaBaselineDefinition.NormalizeOptionalSql(first.Definition)));
            }
        }
    }

    private async Task ReadIndexesAsync(
        ICollection<OperationalSchemaElement> elements,
        IReadOnlySet<string> tableNames,
        CancellationToken cancellationToken)
    {
        await using var command = CreateCommand("""
            SELECT
                table_class.relname,
                index_class.relname,
                index_metadata.indisunique,
                table_attribute.attname,
                index_column.ordinality,
                pg_catalog.pg_get_expr(index_metadata.indpred, index_metadata.indrelid),
                access_method.amname,
                index_metadata.indisvalid,
                index_metadata.indisready
            FROM pg_catalog.pg_index AS index_metadata
            INNER JOIN pg_catalog.pg_class AS table_class
                ON table_class.oid = index_metadata.indrelid
            INNER JOIN pg_catalog.pg_namespace AS table_namespace
                ON table_namespace.oid = table_class.relnamespace
            INNER JOIN pg_catalog.pg_class AS index_class
                ON index_class.oid = index_metadata.indexrelid
            INNER JOIN pg_catalog.pg_am AS access_method
                ON access_method.oid = index_class.relam
            LEFT JOIN pg_catalog.pg_constraint AS backing_constraint
                ON backing_constraint.conindid = index_metadata.indexrelid
               AND backing_constraint.contype IN ('p', 'u')
            LEFT JOIN LATERAL unnest(index_metadata.indkey)
                WITH ORDINALITY AS index_column(attnum, ordinality) ON true
            LEFT JOIN pg_catalog.pg_attribute AS table_attribute
                ON table_attribute.attrelid = table_class.oid
               AND table_attribute.attnum = index_column.attnum
            WHERE table_namespace.nspname = @schema_name
              AND backing_constraint.oid IS NULL
            ORDER BY table_class.relname, index_class.relname, index_column.ordinality;
            """);
        AddParameter(command, "schema_name", SchemaName);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var rows = new List<IndexRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var tableName = reader.GetString(0);
            if (tableNames.Contains(tableName))
            {
                rows.Add(new IndexRow(
                    tableName,
                    reader.GetString(1),
                    reader.GetBoolean(2),
                    reader.IsDBNull(3) ? "<expression>" : reader.GetString(3),
                    reader.GetInt64(4),
                    reader.IsDBNull(5) ? null : reader.GetString(5),
                    reader.GetString(6),
                    reader.GetBoolean(7),
                    reader.GetBoolean(8)));
            }
        }

        foreach (var index in rows.GroupBy(row => (row.TableName, row.IndexName, row.IsUnique)))
        {
            var first = index.First();
            elements.Add(new OperationalSchemaElement(
                "index",
                $"{first.TableName}.{first.IndexName}",
                $"{(first.IsUnique ? "unique" : "non-unique")}|" +
                $"{string.Join(',', index.OrderBy(row => row.Ordinal).Select(row => row.ColumnName))}|" +
                $"predicate:{OperationalSchemaBaselineDefinition.NormalizeOptionalSql(first.Predicate)}|" +
                $"method:{first.AccessMethod}|" +
                $"valid:{ToBoolean(first.IsValid)}|" +
                $"ready:{ToBoolean(first.IsReady)}"));
        }
    }

    private async Task ReadForeignKeysAsync(
        ICollection<OperationalSchemaElement> elements,
        IReadOnlySet<string> tableNames,
        CancellationToken cancellationToken)
    {
        await using var command = CreateCommand("""
            SELECT
                source_table.relname,
                foreign_key.conname,
                source_attribute.attname,
                target_namespace.nspname,
                target_table.relname,
                target_attribute.attname,
                source_column.ordinality,
                foreign_key.confupdtype,
                foreign_key.confdeltype,
                foreign_key.confmatchtype,
                foreign_key.condeferrable,
                foreign_key.condeferred,
                foreign_key.convalidated
            FROM pg_catalog.pg_constraint AS foreign_key
            INNER JOIN pg_catalog.pg_class AS source_table
                ON source_table.oid = foreign_key.conrelid
            INNER JOIN pg_catalog.pg_namespace AS source_namespace
                ON source_namespace.oid = source_table.relnamespace
            INNER JOIN pg_catalog.pg_class AS target_table
                ON target_table.oid = foreign_key.confrelid
            INNER JOIN pg_catalog.pg_namespace AS target_namespace
                ON target_namespace.oid = target_table.relnamespace
            INNER JOIN LATERAL unnest(foreign_key.conkey)
                WITH ORDINALITY AS source_column(attnum, ordinality) ON true
            INNER JOIN LATERAL unnest(foreign_key.confkey)
                WITH ORDINALITY AS target_column(attnum, ordinality)
                ON target_column.ordinality = source_column.ordinality
            INNER JOIN pg_catalog.pg_attribute AS source_attribute
                ON source_attribute.attrelid = source_table.oid
               AND source_attribute.attnum = source_column.attnum
            INNER JOIN pg_catalog.pg_attribute AS target_attribute
                ON target_attribute.attrelid = target_table.oid
               AND target_attribute.attnum = target_column.attnum
            WHERE source_namespace.nspname = @schema_name
              AND foreign_key.contype = 'f'
            ORDER BY source_table.relname, foreign_key.conname, source_column.ordinality;
            """);
        AddParameter(command, "schema_name", SchemaName);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var rows = new List<ForeignKeyRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var tableName = reader.GetString(0);
            if (tableNames.Contains(tableName))
            {
                rows.Add(new ForeignKeyRow(
                    tableName,
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    reader.GetInt64(6),
                    reader.GetChar(7),
                    reader.GetChar(8),
                    reader.GetChar(9),
                    reader.GetBoolean(10),
                    reader.GetBoolean(11),
                    reader.GetBoolean(12)));
            }
        }

        foreach (var foreignKey in rows.GroupBy(row => (row.TableName, row.ConstraintName)))
        {
            var first = foreignKey.First();
            elements.Add(new OperationalSchemaElement(
                "foreign-key",
                $"{first.TableName}.{first.ConstraintName}",
                $"{string.Join(',', foreignKey.OrderBy(row => row.Ordinal).Select(row => row.SourceColumn))}|" +
                $"target-schema:{NormalizeTargetSchema(first.TargetSchema)}|" +
                $"target-table:{first.TargetTable}|" +
                $"{string.Join(',', foreignKey.OrderBy(row => row.Ordinal).Select(row => row.TargetColumn))}|" +
                $"update:{ToReferentialAction(first.UpdateAction)}|" +
                $"delete:{ToReferentialAction(first.DeleteAction)}|" +
                $"match:{ToMatchType(first.MatchType)}|" +
                $"deferrable:{ToBoolean(first.IsDeferrable)}|" +
                $"deferred:{ToBoolean(first.IsDeferred)}|" +
                $"validated:{ToBoolean(first.IsValidated)}"));
        }
    }

    private DbCommand CreateCommand(string commandText)
    {
        ThrowIfDisposed();
        var command = connection.CreateCommand();
        command.CommandText = commandText;
        command.Transaction = transaction;
        return command;
    }

    private async Task<object?> ExecuteScalarAsync(
        string commandText,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        await using var command = CreateCommand(commandText);
        foreach (var parameter in parameters)
        {
            AddParameter(command, parameter.Name, parameter.Value);
        }

        return await command.ExecuteScalarAsync(cancellationToken);
    }

    private static void AddParameter(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    private static string QuoteIdentifier(string identifier) =>
        new NpgsqlCommandBuilder().QuoteIdentifier(identifier);

    private static string ToReferentialAction(char action) => action switch
    {
        'a' => "noaction",
        'r' => "restrict",
        'c' => "cascade",
        'n' => "setnull",
        'd' => "setdefault",
        _ => throw new InvalidOperationException(
            $"Unsupported PostgreSQL referential action code '{action}'.")
    };

    private static string ToMatchType(char matchType) => matchType switch
    {
        'f' => "full",
        'p' => "partial",
        's' => "simple",
        _ => throw new InvalidOperationException(
            $"Unsupported PostgreSQL foreign-key match type '{matchType}'.")
    };

    private string NormalizeTargetSchema(string targetSchema) =>
        string.Equals(targetSchema, SchemaName, StringComparison.Ordinal)
            ? "<current>"
            : targetSchema;

    private static string ToBoolean(bool value) => value ? "true" : "false";

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    private sealed record ConstraintRow(
        string TableName,
        string ConstraintName,
        char Type,
        string? ColumnName,
        long? Ordinal,
        string Definition,
        bool IsDeferrable,
        bool IsDeferred,
        bool IsValidated);

    private sealed record IndexRow(
        string TableName,
        string IndexName,
        bool IsUnique,
        string ColumnName,
        long Ordinal,
        string? Predicate,
        string AccessMethod,
        bool IsValid,
        bool IsReady);

    private sealed record ForeignKeyRow(
        string TableName,
        string ConstraintName,
        string SourceColumn,
        string TargetSchema,
        string TargetTable,
        string TargetColumn,
        long Ordinal,
        char UpdateAction,
        char DeleteAction,
        char MatchType,
        bool IsDeferrable,
        bool IsDeferred,
        bool IsValidated);
}
