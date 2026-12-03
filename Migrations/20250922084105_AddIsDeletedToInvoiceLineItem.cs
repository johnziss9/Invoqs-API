using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Invoqs.API.Migrations
{
    /// <inheritdoc />
    public partial class AddIsDeletedToInvoiceLineItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "InvoiceLineItems",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "InvoiceLineItems");
        }
    }
}
