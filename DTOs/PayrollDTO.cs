using Invoqs.API.Models;

namespace Invoqs.API.DTOs;

/// <summary>
/// One month's payroll, with every payslip it produced.
/// </summary>
public class PayrollRunDTO
{
    public int Id { get; set; }
    public string RunNumber { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }

    public List<PayslipDTO> Payslips { get; set; } = new();

    // Totals across the run, excluding cancelled payslips.
    public int PayslipCount { get; set; }
    public decimal TotalGross { get; set; }
    public decimal TotalEmployeeDeductions { get; set; }
    public decimal TotalNet { get; set; }
    public decimal TotalEmployerCost { get; set; }

    public string PeriodDisplayName => $"{GreekMonths.Name(Month)} {Year}";
}

/// <summary>
/// Slim run shape for the payroll list page.
/// </summary>
public class PayrollRunSummaryDTO
{
    public int Id { get; set; }
    public string RunNumber { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public DateTime CreatedDate { get; set; }
    public int PayslipCount { get; set; }
    public decimal TotalGross { get; set; }
    public decimal TotalNet { get; set; }
    public decimal TotalEmployerCost { get; set; }

    public string PeriodDisplayName => $"{GreekMonths.Name(Month)} {Year}";
}

public class CreatePayrollRunDTO
{
    public int Year { get; set; } = DateTime.Today.Year;
    public int Month { get; set; } = DateTime.Today.Month;
    public string? Notes { get; set; }
}

/// <summary>
/// One employee's pay for one month. Every figure is stored, not recalculated on read.
/// </summary>
public class PayslipDTO
{
    public int Id { get; set; }
    public string PayslipNumber { get; set; } = string.Empty;
    public int PayrollRunId { get; set; }
    public string PayrollRunNumber { get; set; } = string.Empty;

    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeIdCardNumber { get; set; } = string.Empty;
    public string EmployeeSocialInsuranceNumber { get; set; } = string.Empty;
    public string? EmployeeEmail { get; set; }

    public int Year { get; set; }
    public int Month { get; set; }
    public PayslipStatus Status { get; set; }

    // Inputs
    public decimal BasicSalary { get; set; }
    public int DaysAbsent { get; set; }
    public decimal TravelAllowance { get; set; }

    // Derived base
    public decimal ContributionBase { get; set; }

    // Employer contributions
    public decimal HolidayFund { get; set; }
    public decimal SocialInsuranceEmployer { get; set; }
    public decimal GhsEmployer { get; set; }
    public decimal SocialCohesion { get; set; }
    public decimal Redundancy { get; set; }
    public decimal IndustrialTraining { get; set; }
    public decimal TotalEmployerContributions { get; set; }

    // Employee deductions
    public decimal SocialInsuranceEmployee { get; set; }
    public decimal GhsEmployee { get; set; }
    public decimal IncomeTax { get; set; }
    public decimal TotalEmployeeDeductions { get; set; }

    // Outputs
    public decimal NetPay { get; set; }
    public decimal TotalPayable { get; set; }

    // Rate snapshot
    public decimal HolidayFundRate { get; set; }
    public decimal SocialInsuranceEmployerRate { get; set; }
    public decimal GhsEmployerRate { get; set; }
    public decimal SocialCohesionRate { get; set; }
    public decimal RedundancyRate { get; set; }
    public decimal IndustrialTrainingRate { get; set; }
    public decimal SocialInsuranceEmployeeRate { get; set; }
    public decimal GhsEmployeeRate { get; set; }

    // Lifecycle
    public DateTime? IssuedDate { get; set; }
    public bool IsSent { get; set; }
    public DateTime? SentDate { get; set; }
    public DateTime? CancelledDate { get; set; }
    public string? CancellationReason { get; set; }
    public string? CancellationNotes { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }

    public string PeriodDisplayName => $"{GreekMonths.Name(Month)} {Year}";

    public bool IsEditable => Status == PayslipStatus.Draft;

    public string StatusDisplayName => Status switch
    {
        PayslipStatus.Draft => "Πρόχειρο",
        PayslipStatus.Issued => "Εκδόθηκε",
        PayslipStatus.Cancelled => "Ακυρώθηκε",
        _ => "Άγνωστο"
    };

    public string StatusBadgeClass => Status switch
    {
        PayslipStatus.Draft => "bg-secondary",
        PayslipStatus.Issued => "bg-success",
        PayslipStatus.Cancelled => "bg-danger",
        _ => "bg-secondary"
    };

    public string StatusIcon => Status switch
    {
        PayslipStatus.Draft => "bi-pencil-square",
        PayslipStatus.Issued => "bi-check-circle",
        PayslipStatus.Cancelled => "bi-x-circle",
        _ => "bi-question-circle"
    };
}

/// <summary>
/// Changes allowed on a draft payslip. Issued payslips are frozen.
/// </summary>
public class UpdatePayslipDTO
{
    public decimal BasicSalary { get; set; }
    public int DaysAbsent { get; set; }
    public decimal TravelAllowance { get; set; }
}

public class CancelPayslipDTO
{
    public string CancellationReason { get; set; } = string.Empty;
    public string? CancellationNotes { get; set; }
}

public class SendPayslipDTO
{
    public List<string>? RecipientEmails { get; set; }
}

/// <summary>
/// Greek month names. The UI has no localization framework, so these are inline like the
/// rest of the app's Greek strings.
/// </summary>
public static class GreekMonths
{
    private static readonly string[] Names =
    {
        "Ιανουάριος", "Φεβρουάριος", "Μάρτιος", "Απρίλιος", "Μάιος", "Ιούνιος",
        "Ιούλιος", "Αύγουστος", "Σεπτέμβριος", "Οκτώβριος", "Νοέμβριος", "Δεκέμβριος"
    };

    public static string Name(int month) =>
        month >= 1 && month <= 12 ? Names[month - 1] : "Μ/Δ";
}
