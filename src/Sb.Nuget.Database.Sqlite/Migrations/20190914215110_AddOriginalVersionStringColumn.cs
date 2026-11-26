using Microsoft.EntityFrameworkCore.Migrations;

namespace Sb.Nuget.Database.Sqlite.Migrations;

/// <summary>
/// The AddOriginalVersionStringColumn database migration.
/// </summary>
public partial class AddOriginalVersionStringColumn : Migration
{
    /// <inheritdoc/>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "OriginalVersion",
            table: "Packages",
            maxLength: 64,
            nullable: true);
    }

    /// <inheritdoc/>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "OriginalVersion",
            table: "Packages");
    }
}
