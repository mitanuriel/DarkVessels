using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DarkVessels.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AllowLiveSourceSpecificNulls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "selected_offer_fixture_outcome_id",
                table: "purchase_orders",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<string>(
                name: "MarkerSetId",
                table: "investigation_results",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128);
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
                        FROM purchase_orders
                        WHERE selected_offer_fixture_outcome_id IS NULL)
                       OR EXISTS (
                        SELECT 1
                        FROM investigation_results
                        WHERE "MarkerSetId" IS NULL)
                    THEN
                        RAISE EXCEPTION 'Cannot restore fixture-only NOT NULL constraints after live rows exist.';
                    END IF;
                END
                $$;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "selected_offer_fixture_outcome_id",
                table: "purchase_orders",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "MarkerSetId",
                table: "investigation_results",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128,
                oldNullable: true);
        }
    }
}
