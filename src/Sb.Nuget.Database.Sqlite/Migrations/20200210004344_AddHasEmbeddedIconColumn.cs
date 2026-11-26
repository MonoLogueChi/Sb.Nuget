using Microsoft.EntityFrameworkCore.Migrations;

namespace Sb.Nuget.Database.Sqlite.Migrations;

/// <summary>
/// The AddHasEmbeddedIconColumn database migration.
/// </summary>
public partial class AddHasEmbeddedIconColumn : Migration
{
    /// <inheritdoc/>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "HasEmbeddedIcon",
            table: "Packages",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc/>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "HasEmbeddedIcon",
            table: "Packages");
    }
}
