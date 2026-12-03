using FluentValidation;
using Invoqs.API.DTOs;
using Invoqs.API.Interfaces;
using Invoqs.API.Validators;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Invoqs.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employeeService;
    private readonly ILogger<EmployeesController> _logger;

    public EmployeesController(IEmployeeService employeeService, ILogger<EmployeesController> logger)
    {
        _employeeService = employeeService;
        _logger = logger;
    }

    /// <summary>Gets all employees with their year-to-date totals.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<EmployeeDTO>>> GetEmployees()
    {
        _logger.LogInformation("Getting all employees for user {UserId}", User.Identity?.Name);

        try
        {
            var employees = await _employeeService.GetAllEmployeesAsync();
            return Ok(employees);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all employees");
            return StatusCode(500, new { error = "An error occurred while retrieving employees" });
        }
    }

    /// <summary>Gets active employees in a slim shape, for dropdowns.</summary>
    [HttpGet("summaries")]
    public async Task<ActionResult<IEnumerable<EmployeeSummaryDTO>>> GetEmployeeSummaries()
    {
        try
        {
            var summaries = await _employeeService.GetActiveEmployeeSummariesAsync();
            return Ok(summaries);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting employee summaries");
            return StatusCode(500, new { error = "An error occurred while retrieving employees" });
        }
    }

    /// <summary>Gets a single employee.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<EmployeeDTO>> GetEmployee(int id)
    {
        try
        {
            var employee = await _employeeService.GetEmployeeByIdAsync(id);
            if (employee == null)
            {
                _logger.LogWarning("Employee with ID {EmployeeId} not found", id);
                return NotFound($"Employee with ID {id} not found");
            }

            return Ok(employee);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting employee with ID: {EmployeeId}", id);
            return StatusCode(500, new { error = "An error occurred while retrieving the employee" });
        }
    }

    /// <summary>Gets every payslip belonging to an employee, newest first.</summary>
    [HttpGet("{id:int}/payslips")]
    public async Task<ActionResult<IEnumerable<PayslipDTO>>> GetEmployeePayslips(int id)
    {
        try
        {
            var employee = await _employeeService.GetEmployeeByIdAsync(id);
            if (employee == null)
                return NotFound($"Employee with ID {id} not found");

            var payslips = await _employeeService.GetEmployeePayslipsAsync(id);
            return Ok(payslips);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payslips for employee ID: {EmployeeId}", id);
            return StatusCode(500, new { error = "An error occurred while retrieving the payslips" });
        }
    }

    /// <summary>Creates an employee.</summary>
    [HttpPost]
    public async Task<ActionResult<EmployeeDTO>> CreateEmployee(
        CreateEmployeeDTO createEmployeeDto,
        [FromServices] IValidator<CreateEmployeeDTO> validator)
    {
        var validationResult = await validator.ValidateAsync(createEmployeeDto);
        if (!validationResult.IsValid)
            return BadRequest(new { errors = validationResult.Errors.Select(e => new { field = e.PropertyName, message = e.ErrorMessage }) });

        _logger.LogInformation("Creating employee for user {UserId}", User.Identity?.Name);

        try
        {
            var employee = await _employeeService.CreateEmployeeAsync(createEmployeeDto);
            return CreatedAtAction(nameof(GetEmployee), new { id = employee.Id }, employee);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Employee creation failed: {Error}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating employee");
            return StatusCode(500, new { error = "An error occurred while creating the employee" });
        }
    }

    /// <summary>Updates an employee. Existing payslips keep their own snapshot and are untouched.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<EmployeeDTO>> UpdateEmployee(
        int id,
        UpdateEmployeeDTO updateEmployeeDto,
        [FromServices] IValidator<UpdateEmployeeDTO> validator)
    {
        if (validator is UpdateEmployeeValidator typedValidator)
            typedValidator.SetEmployeeIdForUpdate(id);

        var validationResult = await validator.ValidateAsync(updateEmployeeDto);
        if (!validationResult.IsValid)
            return BadRequest(new { errors = validationResult.Errors.Select(e => new { field = e.PropertyName, message = e.ErrorMessage }) });

        _logger.LogInformation("Updating employee with ID: {EmployeeId} for user {UserId}", id, User.Identity?.Name);

        try
        {
            var employee = await _employeeService.UpdateEmployeeAsync(id, updateEmployeeDto);
            if (employee == null)
            {
                _logger.LogWarning("Employee with ID {EmployeeId} not found for update", id);
                return NotFound($"Employee with ID {id} not found");
            }

            return Ok(employee);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Employee update failed: {Error}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating employee with ID: {EmployeeId}", id);
            return StatusCode(500, new { error = "An error occurred while updating the employee" });
        }
    }

    /// <summary>Soft deletes an employee. Refused once they have any payslips.</summary>
    [HttpDelete("{id:int}")]
    public async Task<ActionResult> DeleteEmployee(int id)
    {
        _logger.LogInformation("Deleting employee with ID: {EmployeeId} for user {UserId}", id, User.Identity?.Name);

        try
        {
            var deleted = await _employeeService.DeleteEmployeeAsync(id);
            if (!deleted)
            {
                _logger.LogWarning("Employee with ID {EmployeeId} not found for deletion", id);
                return NotFound($"Employee with ID {id} not found");
            }

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Employee deletion failed: {Error}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting employee with ID: {EmployeeId}", id);
            return StatusCode(500, new { error = "An error occurred while deleting the employee" });
        }
    }
}
