using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Invoqs.API.Migrations
{
    /// <inheritdoc />
    public partial class FixInvoiceStatusEnumValuesIdempotent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // IDEMPOTENT migration - safe to run even if already fixed manually
            // This migration only runs if there are invoices that need fixing

            // Check if there are any Paid invoices (old Status=3) that need to be shifted
            // We detect this by checking if Status=3 invoices exist with PaymentDate set
            // (In old system: Paid=3, In new system: PartiallyPaid=3, Paid=4)

            migrationBuilder.Sql(@"
                DO $$
                DECLARE
                    needs_fix INTEGER;
                BEGIN
                    -- Count invoices with Status=3 that have PaymentDate (these are old 'Paid' invoices)
                    SELECT COUNT(*) INTO needs_fix
                    FROM ""Invoices""
                    WHERE ""Status"" = 3
                      AND ""PaymentDate"" IS NOT NULL
                      AND ""IsDeleted"" = false;

                    -- Only run the fix if we found invoices that need fixing
                    IF needs_fix > 0 THEN
                        -- Fix existing invoice status values to account for new PartiallyPaid status
                        -- Old values: Draft=0, Sent=1, Delivered=2, Paid=3, Overdue=4, Cancelled=5
                        -- New values: Draft=0, Sent=1, Delivered=2, PartiallyPaid=3, Paid=4, Overdue=5, Cancelled=6

                        -- Update in reverse order to avoid conflicts
                        UPDATE ""Invoices""
                        SET ""Status"" = 6
                        WHERE ""Status"" = 5 AND ""IsDeleted"" = false;

                        UPDATE ""Invoices""
                        SET ""Status"" = 5
                        WHERE ""Status"" = 4 AND ""IsDeleted"" = false;

                        UPDATE ""Invoices""
                        SET ""Status"" = 4
                        WHERE ""Status"" = 3 AND ""IsDeleted"" = false;

                        RAISE NOTICE 'Fixed % invoice status values', needs_fix;
                    ELSE
                        RAISE NOTICE 'No invoice status values need fixing - already migrated';
                    END IF;
                END $$;
            ");

            // Create payment records for invoices that are now marked as Paid but have no payment records
            // This is always safe to run (idempotent)
            migrationBuilder.Sql(@"
                INSERT INTO ""InvoicePayments"" (
                    ""InvoiceId"",
                    ""Amount"",
                    ""PaymentDate"",
                    ""PaymentMethod"",
                    ""PaymentReference"",
                    ""Notes"",
                    ""CreatedDate"",
                    ""IsDeleted""
                )
                SELECT
                    i.""Id"",
                    i.""Total"",
                    COALESCE(i.""PaymentDate"", NOW()),
                    COALESCE(i.""PaymentMethod"", 'Bank Transfer'),
                    i.""PaymentReference"",
                    'Payment record created during migration to payment tracking system',
                    NOW(),
                    false
                FROM ""Invoices"" i
                WHERE i.""Status"" = 4
                  AND i.""IsDeleted"" = false
                  AND i.""PaymentDate"" IS NOT NULL
                  AND NOT EXISTS (
                      SELECT 1 FROM ""InvoicePayments""
                      WHERE ""InvoiceId"" = i.""Id"" AND ""IsDeleted"" = false
                  );
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Rollback is not needed for idempotent migration
            // The data is already in the correct state
        }
    }
}
