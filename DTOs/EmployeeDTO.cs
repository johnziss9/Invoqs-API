namespace Invoqs.API.DTOs;

/// <summary>
/// Full employee record, including year-to-date payroll totals.
/// </summary>
public class EmployeeDTO
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;

    /// <summary>Α.Δ.Τ.</summary>
    public string IdCardNumber { get; set; } = string.Empty;

    /// <summary>Α.Κ.Α.</summary>
    public string SocialInsuranceNumber { get; set; } = string.Empty;

    public decimal BasicSalary { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; }
    public string? Notes { get; set; }

    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }

    // Year-to-date totals across non-cancelled payslips for the current calendar year.
    public int TotalPayslips { get; set; }
    public int PayslipsThisYear { get; set; }
    public decimal YtdGross { get; set; }
    public decimal YtdDeductions { get; set; }
    public decimal YtdNet { get; set; }
    public decimal YtdEmployerCost { get; set; }

    public string StatusBadgeClass => IsActive ? "bg-success" : "bg-secondary";
    public string StatusDisplayName => IsActive ? "Ενεργός" : "Ανενεργός";
}

/// <summary>
/// Slim employee shape for lists and dropdowns.
/// </summary>
public class EmployeeSummaryDTO
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public decimal BasicSalary { get; set; }
    public bool IsActive { get; set; }
}

public class CreateEmployeeDTO
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string IdCardNumber { get; set; } = string.Empty;
    public string SocialInsuranceNumber { get; set; } = string.Empty;
    public decimal BasicSalary { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public DateTime StartDate { get; set; } = DateTime.Today;
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Notes { get; set; }
}

public class UpdateEmployeeDTO
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string IdCardNumber { get; set; } = string.Empty;
    public string SocialInsuranceNumber { get; set; } = string.Empty;
    public decimal BasicSalary { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; }
    public string? Notes { get; set; }
}
