using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dact.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAiFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AiCategory",
                table: "Incidents",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AiMatch",
                table: "Incidents",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AiReason",
                table: "Incidents",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AiStatus",
                table: "Incidents",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AiCategory",
                table: "Incidents");

            migrationBuilder.DropColumn(
                name: "AiMatch",
                table: "Incidents");

            migrationBuilder.DropColumn(
                name: "AiReason",
                table: "Incidents");

            migrationBuilder.DropColumn(
                name: "AiStatus",
                table: "Incidents");
        }
    }
}
