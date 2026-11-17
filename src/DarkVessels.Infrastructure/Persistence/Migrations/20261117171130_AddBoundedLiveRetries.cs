using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DarkVessels.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBoundedLiveRetries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "NextAttemptAtUtc",
                table: "investigations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RetryCount",
                table: "investigations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "ix_investigations_live_retry_claim",
                table: "investigations",
                columns: new[] { "SourceMode", "State", "NextAttemptAtUtc" });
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
                        FROM investigations
                        WHERE "RetryCount" <> 0
                           OR "NextAttemptAtUtc" IS NOT NULL)
                    THEN
                        RAISE EXCEPTION 'Cannot remove recorded bounded retry state by down migration.';
                    END IF;
                END
                $$;
                """);

            migrationBuilder.DropIndex(
                name: "ix_investigations_live_retry_claim",
                table: "investigations");

            migrationBuilder.DropColumn(
                name: "NextAttemptAtUtc",
                table: "investigations");

            migrationBuilder.DropColumn(
                name: "RetryCount",
                table: "investigations");
        }
    }
}
