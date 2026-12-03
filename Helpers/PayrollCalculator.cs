using Invoqs.API.Models;

namespace Invoqs.API.Helpers;

/// <summary>
/// The computed lines of a payslip. Every amount is already rounded to two decimal places.
/// </summary>
public record PayslipFigures
{
    public decimal BasicSalary { get; init; }
    public decimal ContributionBase { get; init; }

    // Employer contributions
    public decimal HolidayFund { get; init; }
    public decimal SocialInsuranceEmployer { get; init; }
    public decimal GhsEmployer { get; init; }
    public decimal SocialCohesion { get; init; }
    public decimal Redundancy { get; init; }
    public decimal IndustrialTraining { get; init; }
    public decimal TotalEmployerContributions { get; init; }

    // Employee deductions
    public decimal SocialInsuranceEmployee { get; init; }
    public decimal GhsEmployee { get; init; }
    public decimal IncomeTax { get; init; }
    public decimal TotalEmployeeDeductions { get; init; }

    // Outputs
    public decimal NetPay { get; init; }
    public decimal TravelAllowance { get; init; }
    public decimal TotalPayable { get; init; }
}

/// <summary>
/// Cyprus monthly payroll calculation.
///
/// The one thing that is easy to get wrong: the Holiday Fund contribution is charged on the basic
/// salary and then ADDED to it, and every other contribution is charged on that larger total.
/// So a €2,283.00 salary produces a €2,465.64 contribution base, not €2,283.00. This is confirmed
/// both by the client's own payslip and by the worked example the Cyprus Ministry of Labour
/// publishes.
///
/// Deliberately has no dependency on the database, configuration binding or logging, so it can be
/// tested directly against a known payslip. It is the only place in the feature where a mistake
/// produces silently wrong money.
/// </summary>
public static class PayrollCalculator
{
    public static PayslipFigures Calculate(
        decimal basicSalary,
        PayrollSettings rates,
        decimal travelAllowance = 0m)
    {
        ArgumentNullException.ThrowIfNull(rates);

        if (basicSalary < 0m)
            throw new ArgumentOutOfRangeException(nameof(basicSalary), "Basic salary cannot be negative.");
        if (travelAllowance < 0m)
            throw new ArgumentOutOfRangeException(nameof(travelAllowance), "Travel allowance cannot be negative.");

        // The Holiday Fund is charged on the basic salary alone, capped at the insurable ceiling.
        var holidayFundBase = Math.Min(basicSalary, rates.InsurableEarningsMonthlyCeiling);
        var holidayFund = Percentage(holidayFundBase, rates.HolidayFundRate);

        // Everything else is charged on the basic salary plus that contribution.
        var contributionBase = basicSalary + holidayFund;

        // Social Insurance, Redundancy and Industrial Training share the insurable earnings ceiling.
        var insurableBase = Math.Min(contributionBase, rates.InsurableEarningsMonthlyCeiling);

        // GESY has its own, much higher, ceiling.
        var ghsBase = Math.Min(contributionBase, rates.GhsMonthlyCeiling);

        // The Social Cohesion Fund is uncapped.
        var cohesionBase = contributionBase;

        var socialInsuranceEmployer = Percentage(insurableBase, rates.SocialInsuranceEmployerRate);
        var ghsEmployer = Percentage(ghsBase, rates.GhsEmployerRate);
        var socialCohesion = Percentage(cohesionBase, rates.SocialCohesionRate);
        var redundancy = Percentage(insurableBase, rates.RedundancyRate);
        var industrialTraining = Percentage(insurableBase, rates.IndustrialTrainingRate);

        var socialInsuranceEmployee = Percentage(insurableBase, rates.SocialInsuranceEmployeeRate);
        var ghsEmployee = Percentage(ghsBase, rates.GhsEmployeeRate);

        // The client does not deduct income tax. Their accountant handles it outside this system,
        // so the row exists on the payslip but is always zero.
        const decimal incomeTax = 0m;

        var totalEmployerContributions =
            holidayFund + socialInsuranceEmployer + ghsEmployer + socialCohesion + redundancy + industrialTraining;

        var totalEmployeeDeductions = socialInsuranceEmployee + ghsEmployee + incomeTax;

        // Net pay comes off the basic salary, not off the uplifted contribution base. The Holiday
        // Fund is an employer cost and never reduces what the employee receives.
        var netPay = basicSalary - totalEmployeeDeductions;

        return new PayslipFigures
        {
            BasicSalary = basicSalary,
            ContributionBase = contributionBase,

            HolidayFund = holidayFund,
            SocialInsuranceEmployer = socialInsuranceEmployer,
            GhsEmployer = ghsEmployer,
            SocialCohesion = socialCohesion,
            Redundancy = redundancy,
            IndustrialTraining = industrialTraining,
            TotalEmployerContributions = totalEmployerContributions,

            SocialInsuranceEmployee = socialInsuranceEmployee,
            GhsEmployee = ghsEmployee,
            IncomeTax = incomeTax,
            TotalEmployeeDeductions = totalEmployeeDeductions,

            NetPay = netPay,
            TravelAllowance = travelAllowance,
            TotalPayable = netPay + travelAllowance
        };
    }

    /// <summary>
    /// Each line is rounded on its own before anything is summed, which is what reconciles against
    /// the client's payslip. AwayFromZero rather than the .NET default of banker's rounding.
    /// </summary>
    private static decimal Percentage(decimal amount, decimal ratePercent) =>
        Math.Round(amount * ratePercent / 100m, 2, MidpointRounding.AwayFromZero);
}
