namespace Invoqs.API.Helpers;

/// <summary>
/// Generates and parses payslip numbers in the form PS-2026-0001.
/// </summary>
public static class PayslipNumberGenerator
{
    public static string Generate(int sequenceNumber, DateTime? date = null)
    {
        var year = (date ?? DateTime.UtcNow).Year;
        return $"PS-{year}-{sequenceNumber:D4}";
    }

    public static int GetSequenceFromPayslipNumber(string? payslipNumber)
    {
        if (string.IsNullOrWhiteSpace(payslipNumber)) return 0;

        var parts = payslipNumber.Split('-');
        return parts.Length == 3 && int.TryParse(parts[2], out var sequence) ? sequence : 0;
    }

    public static int? GetYearFromPayslipNumber(string? payslipNumber)
    {
        if (string.IsNullOrWhiteSpace(payslipNumber)) return null;

        var parts = payslipNumber.Split('-');
        return parts.Length == 3 && int.TryParse(parts[1], out var year) ? year : null;
    }
}
