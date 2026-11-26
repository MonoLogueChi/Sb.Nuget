using Microsoft.EntityFrameworkCore.Migrations;

namespace Sb.Nuget.Database.Sqlite.Migrations;

/// <summary>
/// The AddReleaseNotesStringColumn database migration.
/// </summary>
public partial class AddReleaseNotesStringColumn : Migration
{
    /// <inheritdoc/>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ReleaseNotes",
            table: "Packages",
            maxLength: 4000,
            nullable: true);
    }

    /// <inheritdoc/>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ReleaseNotes",
            table: "Packages");
    }
}
