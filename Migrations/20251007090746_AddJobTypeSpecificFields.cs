using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Invoqs.API.Migrations
{
    /// <inheritdoc />
    public partial class AddJobTypeSpecificFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ForkliftSize",
                table: "Jobs",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SandDeliveryMethod",
                table: "Jobs",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SandMaterialType",
                table: "Jobs",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SkipNumber",
                table: "Jobs",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SkipType",
                table: "Jobs",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ForkliftSize",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "SandDeliveryMethod",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "SandMaterialType",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "SkipNumber",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "SkipType",
                table: "Jobs");
        }
    }
}
