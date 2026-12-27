using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arpg.Api.Persistence.Migrations
{
    public partial class SpeedUpMarketSearch : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.CreateIndex(
                name: "IX_market_listings_created_at",
                table: "market_listings",
                column: "created_at",
                filter: "sold_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_market_listings_item_level",
                table: "market_listings",
                column: "item_level",
                filter: "sold_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_market_listings_price",
                table: "market_listings",
                column: "price",
                filter: "sold_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_market_listings_search_text",
                table: "market_listings",
                column: "search_text")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_market_listings_created_at",
                table: "market_listings");

            migrationBuilder.DropIndex(
                name: "IX_market_listings_item_level",
                table: "market_listings");

            migrationBuilder.DropIndex(
                name: "IX_market_listings_price",
                table: "market_listings");

            migrationBuilder.DropIndex(
                name: "IX_market_listings_search_text",
                table: "market_listings");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");
        }
    }
}
