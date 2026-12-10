using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using RestaurantManagement.Infrustructure.Data;

#nullable disable

namespace RestaurantManagement.Api.Migrations;

/// <summary>
/// Collapses the two inventory switches into one. Restaurant.InventoryAllowed is
/// now the only gate, controlled by the platform administrator; the per-branch
/// setting is removed so branches can never drift out of sync with the tenant.
/// </summary>
[DbContext(typeof(RestaurantDbContext))]
[Migration("20261209160000_DropBranchInventoryFlag")]
public partial class DropBranchInventoryFlag : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "InventoryEnabled",
            table: "restaurant_settings");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "InventoryEnabled",
            table: "restaurant_settings",
            type: "bit",
            nullable: false,
            defaultValue: false);
    }
}
