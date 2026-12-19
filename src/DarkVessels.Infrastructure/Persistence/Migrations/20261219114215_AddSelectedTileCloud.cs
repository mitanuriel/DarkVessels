using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DarkVessels.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSelectedTileCloud : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "selected_offer_tile_cloud_percent",
                table: "purchase_orders",
                type: "double precision",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM purchase_orders WHERE selected_offer_tile_cloud_percent IS NOT NULL)
                    THEN
                        RAISE EXCEPTION 'Cannot remove recorded tile cloud percentages by down migration.';
                    END IF;
                END
                $$;
                """);

            migrationBuilder.DropColumn(
                name: "selected_offer_tile_cloud_percent",
                table: "purchase_orders");
        }
    }
}
