using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryRecipes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "menu_item_recipe_lines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MenuItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InventoryItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuantityInBase = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_menu_item_recipe_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_menu_item_recipe_lines_inventory_items_InventoryItemId",
                        column: x => x.InventoryItemId,
                        principalTable: "inventory_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_menu_item_recipe_lines_menu_items_MenuItemId",
                        column: x => x.MenuItemId,
                        principalTable: "menu_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_stock_transactions_order_item_once",
                table: "stock_transactions",
                columns: new[] { "ReferenceType", "ReferenceId", "ItemId" },
                unique: true,
                filter: "[ReferenceType] = 'OrderItem'");

            migrationBuilder.CreateIndex(
                name: "IX_menu_item_recipe_lines_InventoryItemId",
                table: "menu_item_recipe_lines",
                column: "InventoryItemId");

            migrationBuilder.CreateIndex(
                name: "IX_menu_item_recipe_lines_MenuItemId",
                table: "menu_item_recipe_lines",
                column: "MenuItemId");

            migrationBuilder.CreateIndex(
                name: "IX_menu_item_recipe_lines_MenuItemId_InventoryItemId",
                table: "menu_item_recipe_lines",
                columns: new[] { "MenuItemId", "InventoryItemId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "menu_item_recipe_lines");

            migrationBuilder.DropIndex(
                name: "IX_stock_transactions_order_item_once",
                table: "stock_transactions");
        }
    }
}
