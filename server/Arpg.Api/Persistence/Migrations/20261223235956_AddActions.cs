using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arpg.Api.Persistence.Migrations
{
    public partial class AddActions : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "last_batch_id",
                table: "account_saves",
                newName: "last_request_id");

            migrationBuilder.AddColumn<string>(
                name: "last_reply",
                table: "account_saves",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ledger",
                table: "account_saves",
                type: "jsonb",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ground_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    content = table.Column<string>(type: "jsonb", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ground_items", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "trades",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    content = table.Column<string>(type: "jsonb", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trades", x => x.id);
                    table.ForeignKey(
                        name: "FK_trades_accounts_account_id",
                        column: x => x.account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ground_items_expires_at",
                table: "ground_items",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "IX_trades_account_id",
                table: "trades",
                column: "account_id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ground_items");

            migrationBuilder.DropTable(
                name: "trades");

            migrationBuilder.DropColumn(
                name: "last_reply",
                table: "account_saves");

            migrationBuilder.DropColumn(
                name: "ledger",
                table: "account_saves");

            migrationBuilder.RenameColumn(
                name: "last_request_id",
                table: "account_saves",
                newName: "last_batch_id");
        }
    }
}
