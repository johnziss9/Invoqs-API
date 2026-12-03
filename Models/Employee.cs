using System.ComponentModel.DataAnnotations.Schema;

namespace Invoqs.API.Models;

public class Employee
{
    public int Id { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    /// <summary>Α.Δ.Τ. - national identity card number.</summary>
    public string IdCardNumber { get; set; } = string.Empty;

    /// <summary>Α.Κ.Α. - social insurance registration number.</summary>
    public string SocialInsuranceNumber { get; set; } = string.Empty;

    /// <summary>Gross monthly salary. Payslips snapshot this value at generation time.</summary>
    [Column(TypeName = "decimal(10,2)")]
    public decimal BasicSalary { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public bool IsActive { get; set; } = true;

    public string? Notes { get; set; }

    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public bool IsDeleted { get; set; } = false;

    // Navigation properties
    public virtual ICollection<Payslip> Payslips { get; set; } = new List<Payslip>();

    [NotMapped]
    public string FullName => $"{FirstName} {LastName}".Trim();
}
