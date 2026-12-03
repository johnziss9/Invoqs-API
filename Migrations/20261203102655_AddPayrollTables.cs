using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Invoqs.API.Migrations
{
    /// <inheritdoc />
    public partial class AddPayrollTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Employees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FirstName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IdCardNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SocialInsuranceNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    BasicSalary = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    Email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    StartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Employees", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PayrollRuns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RunNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Month = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollRuns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Payslips",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PayslipNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PayrollRunId = table.Column<int>(type: "integer", nullable: false),
                    EmployeeId = table.Column<int>(type: "integer", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Month = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    BasicSalary = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    DaysAbsent = table.Column<int>(type: "integer", nullable: false),
                    TravelAllowance = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    ContributionBase = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    HolidayFund = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    SocialInsuranceEmployer = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    GhsEmployer = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    SocialCohesion = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    Redundancy = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    IndustrialTraining = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    TotalEmployerContributions = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    SocialInsuranceEmployee = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    GhsEmployee = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    IncomeTax = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    TotalEmployeeDeductions = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    NetPay = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    TotalPayable = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    HolidayFundRate = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    SocialInsuranceEmployerRate = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    GhsEmployerRate = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    SocialCohesionRate = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    RedundancyRate = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    IndustrialTrainingRate = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    SocialInsuranceEmployeeRate = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    GhsEmployeeRate = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    IssuedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsSent = table.Column<bool>(type: "boolean", nullable: false),
                    SentDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelledDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancellationReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CancellationNotes = table.Column<string>(type: "text", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Payslips", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Payslips_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Payslips_PayrollRuns_PayrollRunId",
                        column: x => x.PayrollRunId,
                        principalTable: "PayrollRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Employees_SocialInsuranceNumber",
                table: "Employees",
                column: "SocialInsuranceNumber");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollRuns_RunNumber",
                table: "PayrollRuns",
                column: "RunNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayrollRuns_Year_Month",
                table: "PayrollRuns",
                columns: new[] { "Year", "Month" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Payslips_EmployeeId",
                table: "Payslips",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_Payslips_PayrollRunId",
                table: "Payslips",
                column: "PayrollRunId");

            migrationBuilder.CreateIndex(
                name: "IX_Payslips_PayslipNumber",
                table: "Payslips",
                column: "PayslipNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payslips_Year_Month",
                table: "Payslips",
                columns: new[] { "Year", "Month" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Payslips");

            migrationBuilder.DropTable(
                name: "Employees");

            migrationBuilder.DropTable(
                name: "PayrollRuns");
        }
    }
}
