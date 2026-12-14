using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sketch_tale.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class updateDBForInapropriateContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MatchType",
                table: "RestrictedKeywords");

            migrationBuilder.DropColumn(
                name: "SeverityLevel",
                table: "RestrictedKeywords");

            migrationBuilder.DropColumn(
                name: "MatchType",
                table: "ProhibitedThemes");

            migrationBuilder.DropColumn(
                name: "SeverityLevel",
                table: "ProhibitedThemes");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MatchType",
                table: "RestrictedKeywords",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SeverityLevel",
                table: "RestrictedKeywords",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "MatchType",
                table: "ProhibitedThemes",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SeverityLevel",
                table: "ProhibitedThemes",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }
    }
}
