using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace DarkVessels.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialOperationalSchemaBaseline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:postgis", ",,");

            migrationBuilder.CreateTable(
                name: "data_selections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerUserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    OrganisationId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    SourceMode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RequestedCollections = table.Column<string[]>(type: "text[]", nullable: false),
                    AreaOfInterest = table.Column<Polygon>(type: "geometry(Polygon,4326)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_data_selections", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "worker_heartbeats",
                columns: table => new
                {
                    WorkerName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    LastSuccessfulCycleAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_worker_heartbeats", x => x.WorkerName);
                });

            migrationBuilder.CreateTable(
                name: "purchase_orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CheckoutConfirmationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SelectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerUserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    OrganisationId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    selected_offer_source_mode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    selected_offer_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    selected_offer_collection = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    selected_offer_acquired_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    selected_offer_source_identifier = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    selected_offer_minimum_longitude = table.Column<double>(type: "double precision", nullable: false),
                    selected_offer_minimum_latitude = table.Column<double>(type: "double precision", nullable: false),
                    selected_offer_maximum_longitude = table.Column<double>(type: "double precision", nullable: false),
                    selected_offer_maximum_latitude = table.Column<double>(type: "double precision", nullable: false),
                    simulated_quote_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    simulated_quote_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    simulated_quote_label = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    selected_offer_fixture_outcome_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_orders", x => x.Id);
                    table.ForeignKey(
                        name: "fk_purchase_orders_data_selections_selection_id",
                        column: x => x.SelectionId,
                        principalTable: "data_selections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "investigations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CorrelationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceMode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    FixtureOutcome = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    SafeMessageCode = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    FailureCategory = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    PurchaseOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    State = table.Column<int>(type: "integer", nullable: false),
                    AcquiringAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TerminalAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_investigations", x => x.Id);
                    table.ForeignKey(
                        name: "fk_investigations_purchase_orders_purchase_order_id",
                        column: x => x.PurchaseOrderId,
                        principalTable: "purchase_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "investigation_events",
                columns: table => new
                {
                    InvestigationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    CorrelationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    State = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SourceMode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    FailureCategory = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    SafeMessageCode = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_investigation_events", x => new { x.InvestigationId, x.Sequence });
                    table.ForeignKey(
                        name: "fk_investigation_events_investigations_investigation_id",
                        column: x => x.InvestigationId,
                        principalTable: "investigations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "investigation_results",
                columns: table => new
                {
                    InvestigationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ResultId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    SourceMode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SourceIdentifier = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    AcquiredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    PreviewReference = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    ProcessingSummary = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    MarkerSetId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_investigation_results", x => x.InvestigationId);
                    table.ForeignKey(
                        name: "fk_investigation_results_investigations_investigation_id",
                        column: x => x.InvestigationId,
                        principalTable: "investigations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_investigation_events_correlation_id_sequence",
                table: "investigation_events",
                columns: new[] { "CorrelationId", "Sequence" });

            migrationBuilder.CreateIndex(
                name: "ix_investigation_events_investigation_occurred_at_utc",
                table: "investigation_events",
                columns: new[] { "InvestigationId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "ux_investigations_correlation_id",
                table: "investigations",
                column: "CorrelationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_investigations_purchase_order_id",
                table: "investigations",
                column: "PurchaseOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_purchase_orders_SelectionId",
                table: "purchase_orders",
                column: "SelectionId");

            migrationBuilder.CreateIndex(
                name: "ux_purchase_orders_checkout_confirmation_id",
                table: "purchase_orders",
                column: "CheckoutConfirmationId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    RAISE EXCEPTION 'The adopted operational baseline cannot be removed by down migration.';
                END
                $$;
                """);
        }
    }
}
