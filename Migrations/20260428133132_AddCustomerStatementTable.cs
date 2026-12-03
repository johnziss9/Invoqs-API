using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Invoqs.API.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerStatementTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CustomerStatements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StatementNumber = table.Column<string>(type: "text", nullable: false),
                    CustomerId = table.Column<int>(type: "integer", nullable: false),
                    StartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TotalInvoiced = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    TotalVatAmount = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    TotalPaid = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    TotalPartiallyPaid = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    TotalCancelled = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    OutstandingBalance = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    InvoiceCount = table.Column<int>(type: "integer", nullable: false),
                    CancelledInvoiceCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    IsSent = table.Column<bool>(type: "boolean", nullable: false),
                    SentDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDelivered = table.Column<bool>(type: "boolean", nullable: false),
                    DeliveredDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerStatements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerStatements_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerStatements_CustomerId",
                table: "CustomerStatements",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerStatements_StatementNumber",
                table: "CustomerStatements",
                column: "StatementNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomerStatements");
        }
    }
}
