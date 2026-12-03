using Invoqs.API.DTOs;

namespace Invoqs.API.Interfaces;

public interface IEmployeeService
{
    Task<IEnumerable<EmployeeDTO>> GetAllEmployeesAsync();
    Task<EmployeeDTO?> GetEmployeeByIdAsync(int id);
    Task<IEnumerable<EmployeeSummaryDTO>> GetActiveEmployeeSummariesAsync();
    Task<IEnumerable<PayslipDTO>> GetEmployeePayslipsAsync(int employeeId);
    Task<EmployeeDTO> CreateEmployeeAsync(CreateEmployeeDTO createDTO);
    Task<EmployeeDTO?> UpdateEmployeeAsync(int id, UpdateEmployeeDTO updateDTO);
    Task<bool> DeleteEmployeeAsync(int id);
}
