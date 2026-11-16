using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace DarkVessels.Infrastructure.IntegrationTests.Persistence;

/// <summary>
/// Frozen DDL for the last operational schema created with <c>EnsureCreated</c>
/// before migrations were introduced. This definition is intentionally independent
/// of both the migration classes and the current EF model so the adoption proof can
/// detect either one drifting away from the schema that already existed.
/// </summary>
internal static class FrozenLegacyOperationalSchema
{
    public static async Task CreateAsync(DataSelectionDbContext database)
    {
        ArgumentNullException.ThrowIfNull(database);

        var databaseCreator = database.GetService<IRelationalDatabaseCreator>();
        if (await databaseCreator.ExistsAsync())
        {
            throw new InvalidOperationException(
                "The frozen legacy schema may only be created in an absent disposable test database.");
        }

        await databaseCreator.CreateAsync();
        await database.Database.ExecuteSqlRawAsync(Definition);

        var connection = database.Database.GetDbConnection();
        if (connection is not NpgsqlConnection postgresConnection)
        {
            throw new InvalidOperationException(
                "The frozen legacy schema requires an explicit PostgreSQL connection.");
        }

        await postgresConnection.OpenAsync();
        try
        {
            await postgresConnection.ReloadTypesAsync();
        }
        finally
        {
            await postgresConnection.CloseAsync();
        }
    }

    private const string Definition =
        """
        CREATE EXTENSION IF NOT EXISTS postgis;

        CREATE TABLE data_selections (
            "Id" uuid NOT NULL,
            "OwnerUserId" character varying(128) NOT NULL,
            "OrganisationId" character varying(128) NOT NULL,
            "SourceMode" character varying(32) NOT NULL,
            "StartDate" date NOT NULL,
            "EndDate" date NOT NULL,
            "RequestedCollections" text[] NOT NULL,
            "AreaOfInterest" geometry(Polygon,4326) NOT NULL,
            CONSTRAINT "PK_data_selections" PRIMARY KEY ("Id")
        );

        CREATE TABLE worker_heartbeats (
            "WorkerName" character varying(128) NOT NULL,
            "LastSuccessfulCycleAtUtc" timestamp with time zone NOT NULL,
            CONSTRAINT "PK_worker_heartbeats" PRIMARY KEY ("WorkerName")
        );

        CREATE TABLE purchase_orders (
            "Id" uuid NOT NULL,
            "CheckoutConfirmationId" uuid NOT NULL,
            "SelectionId" uuid NOT NULL,
            "OwnerUserId" character varying(128) NOT NULL,
            "OrganisationId" character varying(128) NOT NULL,
            selected_offer_source_mode character varying(32) NOT NULL,
            selected_offer_id character varying(128) NOT NULL,
            selected_offer_collection character varying(32) NOT NULL,
            selected_offer_acquired_at_utc timestamp with time zone NOT NULL,
            selected_offer_source_identifier character varying(256) NOT NULL,
            selected_offer_minimum_longitude double precision NOT NULL,
            selected_offer_minimum_latitude double precision NOT NULL,
            selected_offer_maximum_longitude double precision NOT NULL,
            selected_offer_maximum_latitude double precision NOT NULL,
            simulated_quote_currency character varying(3) NOT NULL,
            simulated_quote_amount numeric(12,2) NOT NULL,
            simulated_quote_label character varying(128) NOT NULL,
            selected_offer_fixture_outcome_id character varying(128) NOT NULL,
            CONSTRAINT "PK_purchase_orders" PRIMARY KEY ("Id"),
            CONSTRAINT fk_purchase_orders_data_selections_selection_id
                FOREIGN KEY ("SelectionId")
                REFERENCES data_selections ("Id")
                ON DELETE RESTRICT
        );

        CREATE TABLE investigations (
            "Id" uuid NOT NULL,
            "CorrelationId" uuid NOT NULL,
            "SourceMode" character varying(32) NOT NULL,
            "FixtureOutcome" character varying(64),
            "SafeMessageCode" character varying(128),
            "FailureCategory" character varying(128),
            "PurchaseOrderId" uuid NOT NULL,
            "State" integer NOT NULL,
            "AcquiringAtUtc" timestamp with time zone,
            "TerminalAtUtc" timestamp with time zone,
            CONSTRAINT "PK_investigations" PRIMARY KEY ("Id"),
            CONSTRAINT fk_investigations_purchase_orders_purchase_order_id
                FOREIGN KEY ("PurchaseOrderId")
                REFERENCES purchase_orders ("Id")
                ON DELETE RESTRICT
        );

        CREATE TABLE investigation_events (
            "InvestigationId" uuid NOT NULL,
            "Sequence" integer NOT NULL,
            "CorrelationId" uuid NOT NULL,
            "OccurredAtUtc" timestamp with time zone NOT NULL,
            "State" character varying(32) NOT NULL,
            "SourceMode" character varying(32) NOT NULL,
            "FailureCategory" character varying(128),
            "SafeMessageCode" character varying(128),
            CONSTRAINT "PK_investigation_events"
                PRIMARY KEY ("InvestigationId", "Sequence"),
            CONSTRAINT fk_investigation_events_investigations_investigation_id
                FOREIGN KEY ("InvestigationId")
                REFERENCES investigations ("Id")
                ON DELETE CASCADE
        );

        CREATE TABLE investigation_results (
            "InvestigationId" uuid NOT NULL,
            "ResultId" character varying(128) NOT NULL,
            "SourceMode" character varying(32) NOT NULL,
            "SourceIdentifier" character varying(256) NOT NULL,
            "AcquiredAtUtc" timestamp with time zone NOT NULL,
            "PreviewReference" character varying(512) NOT NULL,
            "ProcessingSummary" character varying(1024) NOT NULL,
            "MarkerSetId" character varying(128) NOT NULL,
            CONSTRAINT "PK_investigation_results" PRIMARY KEY ("InvestigationId"),
            CONSTRAINT fk_investigation_results_investigations_investigation_id
                FOREIGN KEY ("InvestigationId")
                REFERENCES investigations ("Id")
                ON DELETE CASCADE
        );

        CREATE INDEX ix_investigation_events_correlation_id_sequence
            ON investigation_events ("CorrelationId", "Sequence");
        CREATE INDEX ix_investigation_events_investigation_occurred_at_utc
            ON investigation_events ("InvestigationId", "OccurredAtUtc");
        CREATE UNIQUE INDEX ux_investigations_correlation_id
            ON investigations ("CorrelationId");
        CREATE UNIQUE INDEX ux_investigations_purchase_order_id
            ON investigations ("PurchaseOrderId");
        CREATE INDEX "IX_purchase_orders_SelectionId"
            ON purchase_orders ("SelectionId");
        CREATE UNIQUE INDEX ux_purchase_orders_checkout_confirmation_id
            ON purchase_orders ("CheckoutConfirmationId");
        """;
}
