namespace Invoqs.API.Models;

/// <summary>
/// One month's payroll for the whole company. Groups the payslips generated together.
/// </summary>
public class PayrollRun
{
    public int Id { get; set; }

    public string RunNumber { get; set; } = string.Empty;

    public int Year { get; set; }

    /// <summary>1-12.</summary>
    public int Month { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public bool IsDeleted { get; set; } = false;

    // Navigation properties
    public virtual ICollection<Payslip> Payslips { get; set; } = new List<Payslip>();
}
