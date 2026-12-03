using Microsoft.EntityFrameworkCore;
using Invoqs.API.Models;

namespace Invoqs.API.Data;

public class InvoqsDbContext : DbContext
{
    public InvoqsDbContext(DbContextOptions<InvoqsDbContext> options) : base(options)
    {
    }

    public DbSet<Customer> Customers { get; set; }
    public DbSet<CustomerEmail> CustomerEmails { get; set; }
    public DbSet<Job> Jobs { get; set; }
    public DbSet<Invoice> Invoices { get; set; }
    public DbSet<InvoiceLineItem> InvoiceLineItems { get; set; }
    public DbSet<InvoicePayment> InvoicePayments { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<Receipt> Receipts { get; set; }
    public DbSet<ReceiptInvoice> ReceiptInvoices { get; set; }
    public DbSet<Statement> Statements { get; set; }
    public DbSet<CustomerStatement> CustomerStatements { get; set; }
    public DbSet<BulkEmailLog> BulkEmailLogs { get; set; }
    public DbSet<BulkEmailRecipient> BulkEmailRecipients { get; set; }
    public DbSet<Employee> Employees { get; set; }
    public DbSet<PayrollRun> PayrollRuns { get; set; }
    public DbSet<Payslip> Payslips { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure Customer entity
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Soft delete global query filter
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // Configure CustomerEmail entity
        modelBuilder.Entity<CustomerEmail>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("CURRENT_TIMESTAMP");
            
            // Foreign key relationship
            entity.HasOne(ce => ce.Customer)
                  .WithMany(c => c.Emails)
                  .HasForeignKey(ce => ce.CustomerId)
                  .OnDelete(DeleteBehavior.Cascade);
            
            // Composite index to prevent duplicate emails per customer
            entity.HasIndex(e => new { e.CustomerId, e.Email }).IsUnique();
        });

        // Configure Job entity
        modelBuilder.Entity<Job>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.Type).HasConversion<int>();

            // Foreign key relationship
            entity.HasOne(j => j.Customer)
                  .WithMany(c => c.Jobs)
                  .HasForeignKey(j => j.CustomerId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Foreign key relationship for Invoice (optional)
            entity.HasOne(j => j.Invoice)
                  .WithMany()
                  .HasForeignKey(j => j.InvoiceId)
                  .OnDelete(DeleteBehavior.SetNull);  // Clear reference when invoice deleted

            // Soft delete global query filter
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // Configure Invoice entity
        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.InvoiceNumber).IsUnique();
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.Status).HasConversion<int>();

            // Foreign key relationship
            entity.HasOne(i => i.Customer)
                  .WithMany(c => c.Invoices)
                  .HasForeignKey(i => i.CustomerId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Soft delete global query filter
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // Configure InvoiceLineItem entity
        modelBuilder.Entity<InvoiceLineItem>(entity =>
        {
            entity.HasKey(e => e.Id);

            // Foreign key relationships
            entity.HasOne(ili => ili.Invoice)
                  .WithMany(i => i.LineItems)
                  .HasForeignKey(ili => ili.InvoiceId)
                  .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(ili => ili.Job)
                  .WithMany()
                  .HasForeignKey(ili => ili.JobId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // Configure User entity
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.FirstName).HasMaxLength(50);
            entity.Property(e => e.LastName).HasMaxLength(50);
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
        });

        // Receipt configuration
        modelBuilder.Entity<Receipt>(entity =>
        {
            entity.HasQueryFilter(r => !r.IsDeleted);
            
            entity.HasOne(r => r.Customer)
                .WithMany()
                .HasForeignKey(r => r.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(r => r.ReceiptNumber).IsUnique();
        });

        // ReceiptInvoice configuration
        modelBuilder.Entity<ReceiptInvoice>(entity =>
        {
            entity.HasOne(ri => ri.Receipt)
                .WithMany(r => r.ReceiptInvoices)
                .HasForeignKey(ri => ri.ReceiptId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ri => ri.Invoice)
                .WithMany(i => i.ReceiptInvoices)
                .HasForeignKey(ri => ri.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // InvoicePayment configuration
        modelBuilder.Entity<InvoicePayment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(p => p.Invoice)
                  .WithMany(i => i.Payments)
                  .HasForeignKey(p => p.InvoiceId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasQueryFilter(e => !e.IsDeleted);

            // Indexes for performance
            entity.HasIndex(e => e.InvoiceId);
            entity.HasIndex(e => e.PaymentDate);
        });

        // Statement configuration
        modelBuilder.Entity<Statement>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasIndex(e => e.StatementNumber).IsUnique();
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // CustomerStatement configuration
        modelBuilder.Entity<CustomerStatement>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasIndex(e => e.StatementNumber).IsUnique();
            entity.HasQueryFilter(e => !e.IsDeleted);

            entity.HasOne(s => s.Customer)
                  .WithMany()
                  .HasForeignKey(s => s.CustomerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // BulkEmailLog configuration
        modelBuilder.Entity<BulkEmailLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Subject).HasMaxLength(500);
            entity.Property(e => e.Language).HasMaxLength(5);

            entity.HasOne(l => l.SentByUser)
                  .WithMany()
                  .HasForeignKey(l => l.SentByUserId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // BulkEmailRecipient configuration
        modelBuilder.Entity<BulkEmailRecipient>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CustomerName).HasMaxLength(200);
            entity.Property(e => e.Email).HasMaxLength(200);

            entity.HasOne(r => r.BulkEmailLog)
                  .WithMany(l => l.Recipients)
                  .HasForeignKey(r => r.BulkEmailLogId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.Customer)
                  .WithMany()
                  .HasForeignKey(r => r.CustomerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure Employee entity
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FirstName).HasMaxLength(100);
            entity.Property(e => e.LastName).HasMaxLength(100);
            entity.Property(e => e.IdCardNumber).HasMaxLength(50);
            entity.Property(e => e.SocialInsuranceNumber).HasMaxLength(50);
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.Phone).HasMaxLength(50);
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(e => e.SocialInsuranceNumber);

            // Soft delete global query filter
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // Configure PayrollRun entity
        modelBuilder.Entity<PayrollRun>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RunNumber).HasMaxLength(50);
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(e => e.RunNumber).IsUnique();

            // Only one live run per month. Filtered so a deleted run does not block a new one.
            entity.HasIndex(e => new { e.Year, e.Month })
                  .IsUnique()
                  .HasFilter("\"IsDeleted\" = false");

            // Soft delete global query filter
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // Configure Payslip entity
        modelBuilder.Entity<Payslip>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PayslipNumber).HasMaxLength(50);
            entity.Property(e => e.CancellationReason).HasMaxLength(500);
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.Status).HasConversion<int>();

            entity.HasIndex(e => e.PayslipNumber).IsUnique();
            entity.HasIndex(e => new { e.Year, e.Month });
            entity.HasIndex(e => e.EmployeeId);

            entity.HasOne(p => p.Employee)
                  .WithMany(e => e.Payslips)
                  .HasForeignKey(p => p.EmployeeId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.PayrollRun)
                  .WithMany(r => r.Payslips)
                  .HasForeignKey(p => p.PayrollRunId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Soft delete global query filter
            entity.HasQueryFilter(e => !e.IsDeleted);
        });
    }

    public override int SaveChanges()
    {
        UpdateAuditFields();
        return base.SaveChanges();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateAuditFields();
        return await base.SaveChangesAsync(cancellationToken);
    }

    private void UpdateAuditFields()
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Metadata.FindProperty("CreatedDate") != null)
                    entry.Property("CreatedDate").CurrentValue = DateTime.UtcNow;
            }

            if (entry.State == EntityState.Modified)
            {
                if (entry.Metadata.FindProperty("UpdatedDate") != null)
                    entry.Property("UpdatedDate").CurrentValue = DateTime.UtcNow;
            }
        }
    }
}