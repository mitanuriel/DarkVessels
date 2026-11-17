using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DarkVessels.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOperationalLifecycleMeasurements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeSpan>(
                name: "QueueAge",
                table: "investigation_performance_evidence",
                type: "interval",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RetryCount",
                table: "investigation_performance_evidence",
                type: "integer",
                nullable: true);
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
                        FROM investigation_performance_evidence
                        WHERE "QueueAge" IS NOT NULL
                           OR "RetryCount" IS NOT NULL)
                    THEN
                        RAISE EXCEPTION 'Cannot remove recorded operational lifecycle measurements by down migration.';
                    END IF;
                END
                $$;
                """);

            migrationBuilder.DropColumn(
                name: "QueueAge",
                table: "investigation_performance_evidence");

            migrationBuilder.DropColumn(
                name: "RetryCount",
                table: "investigation_performance_evidence");
        }
    }
}
