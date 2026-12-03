using System.ComponentModel.DataAnnotations.Schema;

namespace Invoqs.API.Models;

/// <summary>
/// One employee's pay for one month. Every figure is stored rather than recalculated on read,
/// and the contribution rates used are snapshotted alongside them, so a payslip reprinted years
/// later shows exactly what the employee was originally given.
/// </summary>
public class Payslip
{
    public int Id { get; set; }

    public string PayslipNumber { get; set; } = string.Empty;

    public int PayrollRunId { get; set; }

    public int EmployeeId { get; set; }

    public int Year { get; set; }

    /// <summary>1-12.</summary>
    public int Month { get; set; }

    public PayslipStatus Status { get; set; }

    // --- Inputs ---

    /// <summary>Gross monthly salary, copied from the employee at generation time.</summary>
    [Column(TypeName = "decimal(10,2)")]
    public decimal BasicSalary { get; set; }

    /// <summary>Μέρες απουσίας. The client does not use this; kept at zero and shown blank.</summary>
    public int DaysAbsent { get; set; }

    /// <summary>Οδοιπορικά. The client does not use this; kept at zero and shown blank.</summary>
    [Column(TypeName = "decimal(10,2)")]
    public decimal TravelAllowance { get; set; }

    // --- Derived base ---

    /// <summary>Basic salary plus the Holiday Fund contribution. All other contributions are charged on this.</summary>
    [Column(TypeName = "decimal(10,2)")]
    public decimal ContributionBase { get; set; }

    // --- Employer contributions (Εργοδοτικές Εισφορές) ---

    [Column(TypeName = "decimal(10,2)")]
    public decimal HolidayFund { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal SocialInsuranceEmployer { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal GhsEmployer { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal SocialCohesion { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Redundancy { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal IndustrialTraining { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal TotalEmployerContributions { get; set; }

    // --- Employee deductions (Αποκοπές υπαλλήλων) ---

    [Column(TypeName = "decimal(10,2)")]
    public decimal SocialInsuranceEmployee { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal GhsEmployee { get; set; }

    /// <summary>Φόρος Εισοδήματος. The client does not deduct tax; kept at zero and shown blank.</summary>
    [Column(TypeName = "decimal(10,2)")]
    public decimal IncomeTax { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal TotalEmployeeDeductions { get; set; }

    // --- Outputs ---

    [Column(TypeName = "decimal(10,2)")]
    public decimal NetPay { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal TotalPayable { get; set; }

    // --- Rate snapshot, as percentages (8.80 means 8.80%) ---

    [Column(TypeName = "decimal(5,2)")]
    public decimal HolidayFundRate { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal SocialInsuranceEmployerRate { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal GhsEmployerRate { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal SocialCohesionRate { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal RedundancyRate { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal IndustrialTrainingRate { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal SocialInsuranceEmployeeRate { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal GhsEmployeeRate { get; set; }

    // --- Lifecycle ---

    public DateTime? IssuedDate { get; set; }
    public bool IsSent { get; set; } = false;
    public DateTime? SentDate { get; set; }
    public DateTime? CancelledDate { get; set; }
    public string? CancellationReason { get; set; }
    public string? CancellationNotes { get; set; }

    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public bool IsDeleted { get; set; } = false;

    // Navigation properties
    public virtual Employee Employee { get; set; } = null!;
    public virtual PayrollRun PayrollRun { get; set; } = null!;
}
