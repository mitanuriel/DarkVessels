using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DarkVessels.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPreviewTemporaryFileCleanupAudits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "preview_temporary_file_cleanup_audits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    StaleBeforeUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EligibleFileCount = table.Column<int>(type: "integer", nullable: false),
                    DeletedFileCount = table.Column<int>(type: "integer", nullable: false),
                    FailedFileCount = table.Column<int>(type: "integer", nullable: false),
                    OutcomeCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_preview_temporary_file_cleanup_audits", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_preview_temporary_file_cleanup_audits_recorded_at_utc",
                table: "preview_temporary_file_cleanup_audits",
                column: "RecordedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM preview_temporary_file_cleanup_audits)
                    THEN
                        RAISE EXCEPTION 'Cannot remove recorded preview temporary-file cleanup audits by down migration.';
                    END IF;
                END
                $$;
                """);

            migrationBuilder.DropTable(
                name: "preview_temporary_file_cleanup_audits");
        }
    }
}
