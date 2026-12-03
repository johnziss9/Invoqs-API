using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Invoqs.API.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerEmailsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Step 1: Create the new CustomerEmails table FIRST
            migrationBuilder.CreateTable(
                name: "CustomerEmails",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CustomerId = table.Column<int>(type: "integer", nullable: false),
                    Email = table.Column<string>(type: "text", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerEmails", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerEmails_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerEmails_CustomerId_Email",
                table: "CustomerEmails",
                columns: new[] { "CustomerId", "Email" },
                unique: true);

            // Step 2: Migrate existing email data from Customers to CustomerEmails
            migrationBuilder.Sql(@"
                INSERT INTO ""CustomerEmails"" (""CustomerId"", ""Email"", ""CreatedDate"")
                SELECT ""Id"", ""Email"", ""CreatedDate""
                FROM ""Customers""
                WHERE ""Email"" IS NOT NULL AND ""Email"" != '';
            ");

            // Step 3: Now safe to drop the old Email column and index
            migrationBuilder.DropIndex(
                name: "IX_Customers_Email",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Customers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Step 1: Re-add the Email column to Customers
            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Customers",
                type: "text",
                nullable: false,
                defaultValue: "");

            // Step 2: Migrate data back from CustomerEmails to Customers (take first email)
            migrationBuilder.Sql(@"
                UPDATE ""Customers"" c
                SET ""Email"" = ce.""Email""
                FROM (
                    SELECT DISTINCT ON (""CustomerId"") ""CustomerId"", ""Email""
                    FROM ""CustomerEmails""
                    ORDER BY ""CustomerId"", ""Id""
                ) ce
                WHERE c.""Id"" = ce.""CustomerId"";
            ");

            // Step 3: Recreate the unique index
            migrationBuilder.CreateIndex(
                name: "IX_Customers_Email",
                table: "Customers",
                column: "Email",
                unique: true);

            // Step 4: Drop the CustomerEmails table
            migrationBuilder.DropTable(
                name: "CustomerEmails");
        }
    }
}