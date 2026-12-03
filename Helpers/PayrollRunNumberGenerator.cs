namespace Invoqs.API.Helpers;

/// <summary>
/// Generates and parses payroll run numbers in the form PR-2026-0001.
/// </summary>
public static class PayrollRunNumberGenerator
{
    public static string Generate(int sequenceNumber, DateTime? date = null)
    {
        var year = (date ?? DateTime.UtcNow).Year;
        return $"PR-{year}-{sequenceNumber:D4}";
    }

    public static int GetSequenceFromRunNumber(string? runNumber)
    {
        if (string.IsNullOrWhiteSpace(runNumber)) return 0;

        var parts = runNumber.Split('-');
        return parts.Length == 3 && int.TryParse(parts[2], out var sequence) ? sequence : 0;
    }

    public static int? GetYearFromRunNumber(string? runNumber)
    {
        if (string.IsNullOrWhiteSpace(runNumber)) return null;

        var parts = runNumber.Split('-');
        return parts.Length == 3 && int.TryParse(parts[1], out var year) ? year : null;
    }
}
