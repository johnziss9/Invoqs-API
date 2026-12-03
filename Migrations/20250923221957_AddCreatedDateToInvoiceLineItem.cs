using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Invoqs.API.Migrations
{
    /// <inheritdoc />
    public partial class AddCreatedDateToInvoiceLineItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedDate",
                table: "InvoiceLineItems",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedDate",
                table: "InvoiceLineItems",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedDate",
                table: "InvoiceLineItems");

            migrationBuilder.DropColumn(
                name: "UpdatedDate",
                table: "InvoiceLineItems");
        }
    }
}
