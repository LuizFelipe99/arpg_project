using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arpg.Api.Persistence.Migrations
{
    public partial class AddMarket : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "market_listings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    seller_name = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    content = table.Column<string>(type: "jsonb", nullable: false),
                    slot = table.Column<string>(type: "text", nullable: false),
                    rarity_id = table.Column<string>(type: "text", nullable: false),
                    item_level = table.Column<int>(type: "integer", nullable: false),
                    search_text = table.Column<string>(type: "text", nullable: false),
                    price = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    sold_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_market_listings", x => x.id);
                    table.CheckConstraint("CK_market_listings_price", "price > 0");
                    table.ForeignKey(
                        name: "FK_market_listings_accounts_account_id",
                        column: x => x.account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_market_listings_account_id",
                table: "market_listings",
                column: "account_id");

            migrationBuilder.CreateIndex(
                name: "IX_market_listings_item_id",
                table: "market_listings",
                column: "item_id",
                unique: true,
                filter: "sold_at IS NULL");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "market_listings");
        }
    }
}
