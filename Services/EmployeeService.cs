using AutoMapper;
using Invoqs.API.Data;
using Invoqs.API.DTOs;
using Invoqs.API.Interfaces;
using Invoqs.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Invoqs.API.Services;

public class EmployeeService : IEmployeeService
{
    private readonly InvoqsDbContext _context;
    private readonly IMapper _mapper;
    private readonly ILogger<EmployeeService> _logger;

    public EmployeeService(InvoqsDbContext context, IMapper mapper, ILogger<EmployeeService> logger)
    {
        _context = context;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<IEnumerable<EmployeeDTO>> GetAllEmployeesAsync()
    {
        _logger.LogInformation("Getting all employees");

        try
        {
            var employees = await _context.Employees
                .Include(e => e.Payslips.Where(p => !p.IsDeleted))
                .OrderBy(e => e.LastName)
                .ThenBy(e => e.FirstName)
                .ToListAsync();

            return employees.Select(MapWithTotals).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all employees");
            throw;
        }
    }

    public async Task<EmployeeDTO?> GetEmployeeByIdAsync(int id)
    {
        _logger.LogInformation("Getting employee with ID: {EmployeeId}", id);

        try
        {
            var employee = await _context.Employees
                .Include(e => e.Payslips.Where(p => !p.IsDeleted))
                .FirstOrDefaultAsync(e => e.Id == id);

            return employee == null ? null : MapWithTotals(employee);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting employee with ID: {EmployeeId}", id);
            throw;
        }
    }

    public async Task<IEnumerable<EmployeeSummaryDTO>> GetActiveEmployeeSummariesAsync()
    {
        _logger.LogInformation("Getting active employee summaries");

        try
        {
            var employees = await _context.Employees
                .Where(e => e.IsActive)
                .OrderBy(e => e.LastName)
                .ThenBy(e => e.FirstName)
                .ToListAsync();

            return _mapper.Map<List<EmployeeSummaryDTO>>(employees);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting active employee summaries");
            throw;
        }
    }

    public async Task<IEnumerable<PayslipDTO>> GetEmployeePayslipsAsync(int employeeId)
    {
        _logger.LogInformation("Getting payslips for employee ID: {EmployeeId}", employeeId);

        try
        {
            var payslips = await _context.Payslips
                .Include(p => p.Employee)
                .Include(p => p.PayrollRun)
                .Where(p => p.EmployeeId == employeeId)
                .OrderByDescending(p => p.Year)
                .ThenByDescending(p => p.Month)
                .ToListAsync();

            return _mapper.Map<List<PayslipDTO>>(payslips);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payslips for employee ID: {EmployeeId}", employeeId);
            throw;
        }
    }

    public async Task<EmployeeDTO> CreateEmployeeAsync(CreateEmployeeDTO createDTO)
    {
        _logger.LogInformation("Creating employee: {FirstName} {LastName}", createDTO.FirstName, createDTO.LastName);

        try
        {
            var employee = _mapper.Map<Employee>(createDTO);
            employee.CreatedDate = DateTime.UtcNow;

            // Npgsql rejects DateTime with Kind=Unspecified against "timestamp with time zone",
            // and that is what a plain date off the wire arrives as. Same treatment the statement
            // services give their incoming dates.
            employee.StartDate = employee.StartDate.ToUniversalTime();
            employee.EndDate = employee.EndDate?.ToUniversalTime();

            _context.Employees.Add(employee);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Created employee with ID: {EmployeeId}", employee.Id);
            return MapWithTotals(employee);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating employee");
            throw;
        }
    }

    public async Task<EmployeeDTO?> UpdateEmployeeAsync(int id, UpdateEmployeeDTO updateDTO)
    {
        _logger.LogInformation("Updating employee with ID: {EmployeeId}", id);

        try
        {
            var employee = await _context.Employees
                .Include(e => e.Payslips.Where(p => !p.IsDeleted))
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null)
            {
                _logger.LogWarning("Employee with ID {EmployeeId} not found for update", id);
                return null;
            }

            _mapper.Map(updateDTO, employee);
            employee.UpdatedDate = DateTime.UtcNow;
            employee.StartDate = employee.StartDate.ToUniversalTime();
            employee.EndDate = employee.EndDate?.ToUniversalTime();

            await _context.SaveChangesAsync();

            // Changing the salary deliberately does not touch existing payslips. They hold their
            // own snapshot of what was actually paid.
            return MapWithTotals(employee);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating employee with ID: {EmployeeId}", id);
            throw;
        }
    }

    public async Task<bool> DeleteEmployeeAsync(int id)
    {
        _logger.LogInformation("Deleting employee with ID: {EmployeeId}", id);

        try
        {
            var employee = await _context.Employees
                .Include(e => e.Payslips.Where(p => !p.IsDeleted))
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null)
            {
                _logger.LogWarning("Employee with ID {EmployeeId} not found for deletion", id);
                return false;
            }

            // Payroll records have to survive the employee leaving, so an employee who has ever
            // been paid cannot be removed. Mark them inactive instead.
            if (employee.Payslips.Any())
            {
                throw new InvalidOperationException(
                    $"Ο υπάλληλος έχει {employee.Payslips.Count} μισθοδοσίες και δεν μπορεί να διαγραφεί. " +
                    "Ορίστε τον ως ανενεργό.");
            }

            employee.IsDeleted = true;
            employee.UpdatedDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Deleted employee with ID: {EmployeeId}", id);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting employee with ID: {EmployeeId}", id);
            throw;
        }
    }

    /// <summary>
    /// Maps the entity and fills in the year-to-date totals, which AutoMapper leaves alone because
    /// they depend on the current calendar year. Cancelled payslips are excluded: they represent
    /// pay that was superseded, not pay that was received.
    /// </summary>
    private EmployeeDTO MapWithTotals(Employee employee)
    {
        var dto = _mapper.Map<EmployeeDTO>(employee);

        var payslips = employee.Payslips.Where(p => !p.IsDeleted).ToList();
        var currentYear = DateTime.UtcNow.Year;
        var countable = payslips.Where(p => p.Status != PayslipStatus.Cancelled).ToList();
        var thisYear = countable.Where(p => p.Year == currentYear).ToList();

        dto.TotalPayslips = countable.Count;
        dto.PayslipsThisYear = thisYear.Count;
        dto.YtdGross = thisYear.Sum(p => p.BasicSalary);
        dto.YtdDeductions = thisYear.Sum(p => p.TotalEmployeeDeductions);
        dto.YtdNet = thisYear.Sum(p => p.NetPay);
        dto.YtdEmployerCost = thisYear.Sum(p => p.TotalEmployerContributions);

        return dto;
    }
}
