using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sb.Nuget.Database.Sqlite.Migrations
{
    /// <summary>
    /// The AddCachedFromToPackage database migration.
    /// </summary>
    public partial class AddCachedFromToPackage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CachedFrom",
                table: "Packages",
                type: "TEXT",
                maxLength: 4000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CachedFrom",
                table: "Packages");
        }
    }
}
