using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhiteLabel.Host.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantThemeExtras : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ThemeExtras",
                table: "Tenants",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ThemeExtras",
                table: "Tenants");
        }
    }
}
