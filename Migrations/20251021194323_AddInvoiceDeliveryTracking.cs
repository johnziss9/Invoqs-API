using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Invoqs.API.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoiceDeliveryTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeliveredDate",
                table: "Invoices",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDelivered",
                table: "Invoices",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsSent",
                table: "Invoices",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeliveredDate",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "IsDelivered",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "IsSent",
                table: "Invoices");
        }
    }
}
