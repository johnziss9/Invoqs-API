using Invoqs.API.DTOs;

namespace Invoqs.API.Interfaces;

public interface IPayrollService
{
    Task<IEnumerable<PayrollRunSummaryDTO>> GetAllRunsAsync();
    Task<PayrollRunDTO?> GetRunByIdAsync(int id);
    Task<PayrollRunDTO> CreateRunAsync(CreatePayrollRunDTO createDTO);
    Task<bool> DeleteRunAsync(int id);

    Task<PayslipDTO?> GetPayslipByIdAsync(int id);
    Task<PayslipDTO?> UpdatePayslipAsync(int id, UpdatePayslipDTO updateDTO);
    Task<PayslipDTO?> IssuePayslipAsync(int id);
    Task<PayslipDTO?> CancelPayslipAsync(int id, CancelPayslipDTO cancelDTO);

    /// <summary>
    /// Generates a replacement draft for a cancelled payslip, in the same run and month.
    /// </summary>
    Task<PayslipDTO?> RegeneratePayslipAsync(int cancelledPayslipId);

    Task<PayslipDTO?> SendPayslipAsync(int id, List<string>? recipientEmails = null);
}
