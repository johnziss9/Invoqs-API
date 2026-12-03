namespace Invoqs.API.Models;

/// <summary>
/// Cyprus payroll contribution rates and ceilings, bound from the "PayrollSettings" section of
/// configuration. Rates change most years, so they live here rather than in code. Whatever is in
/// force at generation time is copied onto each payslip, so changing these never alters a payslip
/// that has already been produced.
/// </summary>
public class PayrollSettings
{
    // Rates as percentages: 8.80 means 8.80%.

    /// <summary>Ταμείο Αδειών. Charged on the basic salary, then added to it to form the base for everything else.</summary>
    public decimal HolidayFundRate { get; set; } = 8.00m;

    /// <summary>Ταμείο Κοιν. Ασφαλίσεων, employer share.</summary>
    public decimal SocialInsuranceEmployerRate { get; set; } = 8.80m;

    /// <summary>Σχέδιο Υγείας (GESY), employer share.</summary>
    public decimal GhsEmployerRate { get; set; } = 2.90m;

    /// <summary>Ταμείο Κοινωνικής Συνοχής.</summary>
    public decimal SocialCohesionRate { get; set; } = 2.00m;

    /// <summary>Ταμείο Πλεονάζοντος Προσωπικού.</summary>
    public decimal RedundancyRate { get; set; } = 1.20m;

    /// <summary>Ταμείο Βιομηχανικής Κατάρτισης.</summary>
    public decimal IndustrialTrainingRate { get; set; } = 0.50m;

    /// <summary>Ταμείο Κοιν. Ασφαλίσεων, employee share.</summary>
    public decimal SocialInsuranceEmployeeRate { get; set; } = 8.80m;

    /// <summary>Σχέδιο Υγείας (GESY), employee share.</summary>
    public decimal GhsEmployeeRate { get; set; } = 2.65m;

    /// <summary>
    /// Monthly ceiling on insurable earnings for Social Insurance, Holiday Fund, Redundancy and
    /// Industrial Training. €5,742 from 1 January 2026.
    /// </summary>
    public decimal InsurableEarningsMonthlyCeiling { get; set; } = 5742.00m;

    /// <summary>
    /// Monthly ceiling for GESY, being the €180,000 annual cap divided by twelve.
    /// </summary>
    public decimal GhsMonthlyCeiling { get; set; } = 15000.00m;
}
