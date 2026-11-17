using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DarkVessels.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceEvidence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "investigation_performance_evidence",
                columns: table => new
                {
                    InvestigationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CatalogueQueryDuration = table.Column<TimeSpan>(type: "interval", nullable: true),
                    AcquisitionDuration = table.Column<TimeSpan>(type: "interval", nullable: true),
                    ProcessingDuration = table.Column<TimeSpan>(type: "interval", nullable: true),
                    TotalJobDuration = table.Column<TimeSpan>(type: "interval", nullable: true),
                    ProductCount = table.Column<int>(type: "integer", nullable: true),
                    TransferredOrProducedByteCount = table.Column<long>(type: "bigint", nullable: true),
                    MaximumPreviewWidthPixels = table.Column<int>(type: "integer", nullable: true),
                    MaximumPreviewHeightPixels = table.Column<int>(type: "integer", nullable: true),
                    MaximumPreviewBytes = table.Column<long>(type: "bigint", nullable: true),
                    AcquisitionTimeout = table.Column<TimeSpan>(type: "interval", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_investigation_performance_evidence", x => x.InvestigationId);
                    table.ForeignKey(
                        name: "fk_investigation_performance_evidence_investigations_investigation_id",
                        column: x => x.InvestigationId,
                        principalTable: "investigations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM investigation_performance_evidence)
                    THEN
                        RAISE EXCEPTION 'Cannot remove recorded performance evidence by down migration.';
                    END IF;
                END
                $$;
                """);

            migrationBuilder.DropTable(
                name: "investigation_performance_evidence");
        }
    }
}
