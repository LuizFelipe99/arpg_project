using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arpg.Api.Persistence.Migrations
{
    public partial class AddMarketCurrency : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "currency_id",
                table: "market_listings",
                type: "text",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "currency_id",
                table: "market_listings");
        }
    }
}
