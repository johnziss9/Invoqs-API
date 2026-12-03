using Invoqs.API.Helpers;
using Invoqs.API.Models;
using Xunit;

namespace Invoqs.API.Tests;

public class PayrollCalculatorTests
{
    /// <summary>
    /// The rates in force for 2026, matching the defaults in appsettings.json.
    /// </summary>
    private static PayrollSettings Rates2026 => new();

    /// <summary>
    /// The client's actual September 2026 payslip for Ανδρέας Σάββα. Every figure here was taken
    /// off the printed payslip they supplied, so if this test fails the calculator disagrees with
    /// what their accountant produced by hand.
    /// </summary>
    [Fact]
    public void Calculate_RealSeptember2026Payslip_MatchesToTheCent()
    {
        var result = PayrollCalculator.Calculate(2283.00m, Rates2026);

        // The Holiday Fund is charged on the basic salary and then added to it.
        Assert.Equal(182.64m, result.HolidayFund);
        Assert.Equal(2465.64m, result.ContributionBase);

        // Employer contributions (Εργοδοτικές Εισφορές)
        Assert.Equal(216.98m, result.SocialInsuranceEmployer);
        Assert.Equal(71.50m, result.GhsEmployer);
        Assert.Equal(49.31m, result.SocialCohesion);
        Assert.Equal(29.59m, result.Redundancy);
        Assert.Equal(12.33m, result.IndustrialTraining);
        Assert.Equal(562.35m, result.TotalEmployerContributions);

        // Employee deductions (Αποκοπές υπαλλήλων)
        Assert.Equal(216.98m, result.SocialInsuranceEmployee);
        Assert.Equal(65.34m, result.GhsEmployee);
        Assert.Equal(0m, result.IncomeTax);
        Assert.Equal(282.32m, result.TotalEmployeeDeductions);

        // ΚΑΘΑΡΕΣ ΑΠΟΛΑΒΕΣ
        Assert.Equal(2000.68m, result.NetPay);
        Assert.Equal(2000.68m, result.TotalPayable);
    }

    /// <summary>
    /// A second salary checked independently, to catch anything that happens to be right only for
    /// the one payslip above.
    /// </summary>
    [Fact]
    public void Calculate_FifteenHundred_ProducesExpectedLines()
    {
        var result = PayrollCalculator.Calculate(1500.00m, Rates2026);

        Assert.Equal(120.00m, result.HolidayFund);
        Assert.Equal(1620.00m, result.ContributionBase);
        Assert.Equal(142.56m, result.SocialInsuranceEmployer);
        Assert.Equal(46.98m, result.GhsEmployer);
        Assert.Equal(32.40m, result.SocialCohesion);
        Assert.Equal(19.44m, result.Redundancy);
        Assert.Equal(8.10m, result.IndustrialTraining);
        Assert.Equal(369.48m, result.TotalEmployerContributions);

        Assert.Equal(142.56m, result.SocialInsuranceEmployee);
        Assert.Equal(42.93m, result.GhsEmployee);
        Assert.Equal(185.49m, result.TotalEmployeeDeductions);
        Assert.Equal(1314.51m, result.NetPay);
    }

    /// <summary>
    /// No real employee is anywhere near the €5,742 insurable earnings ceiling, so nothing in
    /// production will ever exercise this path. That is exactly why it needs a test.
    /// </summary>
    [Fact]
    public void Calculate_AboveInsurableCeiling_CapsTheCappedFundsOnly()
    {
        var result = PayrollCalculator.Calculate(10000.00m, Rates2026);

        // Holiday Fund is capped at the ceiling: 5,742 x 8%, not 10,000 x 8%.
        Assert.Equal(459.36m, result.HolidayFund);
        Assert.Equal(10459.36m, result.ContributionBase);

        // Social Insurance, Redundancy and Industrial Training are all capped at 5,742.
        Assert.Equal(505.30m, result.SocialInsuranceEmployer);
        Assert.Equal(505.30m, result.SocialInsuranceEmployee);
        Assert.Equal(68.90m, result.Redundancy);
        Assert.Equal(28.71m, result.IndustrialTraining);

        // GESY has a far higher ceiling, so it is charged on the full base.
        Assert.Equal(303.32m, result.GhsEmployer);
        Assert.Equal(277.17m, result.GhsEmployee);

        // The Social Cohesion Fund is uncapped.
        Assert.Equal(209.19m, result.SocialCohesion);

        Assert.Equal(782.47m, result.TotalEmployeeDeductions);
        Assert.Equal(9217.53m, result.NetPay);
    }

    [Fact]
    public void Calculate_NetPayComesOffBasicSalaryNotTheUpliftedBase()
    {
        var result = PayrollCalculator.Calculate(2283.00m, Rates2026);

        // The Holiday Fund is an employer cost; it must never reduce what the employee receives.
        Assert.Equal(result.BasicSalary - result.TotalEmployeeDeductions, result.NetPay);
        Assert.True(result.NetPay < result.BasicSalary);
        Assert.True(result.ContributionBase > result.BasicSalary);
    }

    [Fact]
    public void Calculate_TotalsEqualTheSumOfTheirLines()
    {
        var result = PayrollCalculator.Calculate(1837.45m, Rates2026);

        var employerSum = result.HolidayFund
                          + result.SocialInsuranceEmployer
                          + result.GhsEmployer
                          + result.SocialCohesion
                          + result.Redundancy
                          + result.IndustrialTraining;
        Assert.Equal(employerSum, result.TotalEmployerContributions);

        var employeeSum = result.SocialInsuranceEmployee + result.GhsEmployee + result.IncomeTax;
        Assert.Equal(employeeSum, result.TotalEmployeeDeductions);
    }

    [Fact]
    public void Calculate_EveryAmountIsRoundedToTwoDecimalPlaces()
    {
        // 1234.56 was picked because several of its contribution lines land on a third decimal.
        var result = PayrollCalculator.Calculate(1234.56m, Rates2026);

        foreach (var amount in new[]
                 {
                     result.HolidayFund, result.SocialInsuranceEmployer, result.GhsEmployer,
                     result.SocialCohesion, result.Redundancy, result.IndustrialTraining,
                     result.SocialInsuranceEmployee, result.GhsEmployee
                 })
        {
            Assert.Equal(amount, Math.Round(amount, 2));
        }
    }

    [Fact]
    public void Calculate_TravelAllowanceIsAddedAfterNetAndIsNotContributory()
    {
        var without = PayrollCalculator.Calculate(2283.00m, Rates2026);
        var with = PayrollCalculator.Calculate(2283.00m, Rates2026, travelAllowance: 150.00m);

        // Travel allowance must not move the contribution base or any deduction.
        Assert.Equal(without.ContributionBase, with.ContributionBase);
        Assert.Equal(without.TotalEmployeeDeductions, with.TotalEmployeeDeductions);
        Assert.Equal(without.TotalEmployerContributions, with.TotalEmployerContributions);
        Assert.Equal(without.NetPay, with.NetPay);

        // It only shows up in the final payable figure.
        Assert.Equal(2150.68m, with.TotalPayable);
    }

    [Fact]
    public void Calculate_ZeroSalary_ProducesAllZeros()
    {
        var result = PayrollCalculator.Calculate(0m, Rates2026);

        Assert.Equal(0m, result.HolidayFund);
        Assert.Equal(0m, result.ContributionBase);
        Assert.Equal(0m, result.TotalEmployerContributions);
        Assert.Equal(0m, result.TotalEmployeeDeductions);
        Assert.Equal(0m, result.NetPay);
    }

    [Fact]
    public void Calculate_NegativeSalary_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PayrollCalculator.Calculate(-1m, Rates2026));
    }

    [Fact]
    public void Calculate_NullRates_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => PayrollCalculator.Calculate(1000m, null!));
    }
}
