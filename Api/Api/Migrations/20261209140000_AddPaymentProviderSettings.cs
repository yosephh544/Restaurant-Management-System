using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using RestaurantManagement.Infrustructure.Data;

#nullable disable

namespace RestaurantManagement.Api.Migrations;

/// <summary>
/// Platform-level registry of payment integrations (Telebirr, CBE, Arif Pay, ...).
/// Rows are seeded at startup and drive both the gateway health check and which
/// payment systems restaurants are allowed to use.
/// </summary>
[DbContext(typeof(RestaurantDbContext))]
[Migration("20261209140000_AddPaymentProviderSettings")]
public partial class AddPaymentProviderSettings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "payment_provider_settings",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                ProbeUrl = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                IsAvailable = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                SortOrder = table.Column<int>(type: "int", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_payment_provider_settings", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_payment_provider_settings_Code",
            table: "payment_provider_settings",
            column: "Code",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "payment_provider_settings");
    }
}
