using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using RestaurantManagement.Infrustructure.Data;

#nullable disable

namespace RestaurantManagement.Api.Migrations;

/// <summary>
/// Adds the platform-level inventory kill switch. Existing restaurants keep the
/// module available so behaviour does not change until the SuperAdmin withdraws it.
/// </summary>
[DbContext(typeof(RestaurantDbContext))]
[Migration("20261209120000_AddRestaurantInventoryAllowed")]
public partial class AddRestaurantInventoryAllowed : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "InventoryAllowed",
            table: "restaurants",
            type: "bit",
            nullable: false,
            defaultValue: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "InventoryAllowed",
            table: "restaurants");
    }
}
