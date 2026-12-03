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
public class PayrollController : ControllerBase
{
    private readonly IPayrollService _payrollService;
    private readonly IPdfService _pdfService;
    private readonly ILogger<PayrollController> _logger;

    public PayrollController(
        IPayrollService payrollService,
        IPdfService pdfService,
        ILogger<PayrollController> logger)
    {
        _payrollService = payrollService;
        _pdfService = pdfService;
        _logger = logger;
    }

    // ---------- Runs ----------

    /// <summary>Gets every monthly payroll run, newest first.</summary>
    [HttpGet("runs")]
    public async Task<ActionResult<IEnumerable<PayrollRunSummaryDTO>>> GetRuns()
    {
        try
        {
            var runs = await _payrollService.GetAllRunsAsync();
            return Ok(runs);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payroll runs");
            return StatusCode(500, new { error = "An error occurred while retrieving payroll runs" });
        }
    }

    /// <summary>Gets one run with all of its payslips.</summary>
    [HttpGet("runs/{id:int}")]
    public async Task<ActionResult<PayrollRunDTO>> GetRun(int id)
    {
        try
        {
            var run = await _payrollService.GetRunByIdAsync(id);
            if (run == null)
            {
                _logger.LogWarning("Payroll run with ID {RunId} not found", id);
                return NotFound($"Payroll run with ID {id} not found");
            }

            return Ok(run);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payroll run with ID: {RunId}", id);
            return StatusCode(500, new { error = "An error occurred while retrieving the payroll run" });
        }
    }

    /// <summary>Creates a run for a month and generates a draft payslip for every active employee.</summary>
    [HttpPost("runs")]
    public async Task<ActionResult<PayrollRunDTO>> CreateRun(
        CreatePayrollRunDTO createRunDto,
        [FromServices] IValidator<CreatePayrollRunDTO> validator)
    {
        var validationResult = await validator.ValidateAsync(createRunDto);
        if (!validationResult.IsValid)
            return BadRequest(new { errors = validationResult.Errors.Select(e => new { field = e.PropertyName, message = e.ErrorMessage }) });

        _logger.LogInformation("Creating payroll run for {Month}/{Year} for user {UserId}",
            createRunDto.Month, createRunDto.Year, User.Identity?.Name);

        try
        {
            var run = await _payrollService.CreateRunAsync(createRunDto);
            return CreatedAtAction(nameof(GetRun), new { id = run.Id }, run);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Payroll run creation failed: {Error}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating payroll run");
            return StatusCode(500, new { error = "An error occurred while creating the payroll run" });
        }
    }

    /// <summary>Soft deletes a run. Refused once any of its payslips have been issued.</summary>
    [HttpDelete("runs/{id:int}")]
    public async Task<ActionResult> DeleteRun(int id)
    {
        _logger.LogInformation("Deleting payroll run with ID: {RunId} for user {UserId}", id, User.Identity?.Name);

        try
        {
            var deleted = await _payrollService.DeleteRunAsync(id);
            if (!deleted)
                return NotFound($"Payroll run with ID {id} not found");

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Payroll run deletion failed: {Error}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting payroll run with ID: {RunId}", id);
            return StatusCode(500, new { error = "An error occurred while deleting the payroll run" });
        }
    }

    // ---------- Payslips ----------

    /// <summary>Gets one payslip with its full breakdown.</summary>
    [HttpGet("payslips/{id:int}")]
    public async Task<ActionResult<PayslipDTO>> GetPayslip(int id)
    {
        try
        {
            var payslip = await _payrollService.GetPayslipByIdAsync(id);
            if (payslip == null)
                return NotFound($"Payslip with ID {id} not found");

            return Ok(payslip);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payslip with ID: {PayslipId}", id);
            return StatusCode(500, new { error = "An error occurred while retrieving the payslip" });
        }
    }

    /// <summary>Updates a draft payslip and recalculates it. Issued payslips are frozen.</summary>
    [HttpPut("payslips/{id:int}")]
    public async Task<ActionResult<PayslipDTO>> UpdatePayslip(
        int id,
        UpdatePayslipDTO updatePayslipDto,
        [FromServices] IValidator<UpdatePayslipDTO> validator)
    {
        if (validator is UpdatePayslipValidator typedValidator)
            typedValidator.SetPayslipIdForUpdate(id);

        var validationResult = await validator.ValidateAsync(updatePayslipDto);
        if (!validationResult.IsValid)
            return BadRequest(new { errors = validationResult.Errors.Select(e => new { field = e.PropertyName, message = e.ErrorMessage }) });

        _logger.LogInformation("Updating payslip with ID: {PayslipId} for user {UserId}", id, User.Identity?.Name);

        try
        {
            var payslip = await _payrollService.UpdatePayslipAsync(id, updatePayslipDto);
            if (payslip == null)
                return NotFound($"Payslip with ID {id} not found");

            return Ok(payslip);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Payslip update failed: {Error}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating payslip with ID: {PayslipId}", id);
            return StatusCode(500, new { error = "An error occurred while updating the payslip" });
        }
    }

    /// <summary>Marks a payslip as issued, freezing its figures.</summary>
    [HttpPost("payslips/{id:int}/issue")]
    public async Task<ActionResult<PayslipDTO>> IssuePayslip(int id)
    {
        _logger.LogInformation("Issuing payslip with ID: {PayslipId} for user {UserId}", id, User.Identity?.Name);

        try
        {
            var payslip = await _payrollService.IssuePayslipAsync(id);
            if (payslip == null)
                return NotFound($"Payslip with ID {id} not found");

            return Ok(payslip);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Payslip issue failed: {Error}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error issuing payslip with ID: {PayslipId}", id);
            return StatusCode(500, new { error = "An error occurred while issuing the payslip" });
        }
    }

    /// <summary>Cancels a payslip, keeping it on record with a reason.</summary>
    [HttpPost("payslips/{id:int}/cancel")]
    public async Task<ActionResult<PayslipDTO>> CancelPayslip(
        int id,
        CancelPayslipDTO cancelPayslipDto,
        [FromServices] IValidator<CancelPayslipDTO> validator)
    {
        var validationResult = await validator.ValidateAsync(cancelPayslipDto);
        if (!validationResult.IsValid)
            return BadRequest(new { errors = validationResult.Errors.Select(e => new { field = e.PropertyName, message = e.ErrorMessage }) });

        _logger.LogInformation("Cancelling payslip with ID: {PayslipId} for user {UserId}", id, User.Identity?.Name);

        try
        {
            var payslip = await _payrollService.CancelPayslipAsync(id, cancelPayslipDto);
            if (payslip == null)
                return NotFound($"Payslip with ID {id} not found");

            return Ok(payslip);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Payslip cancellation failed: {Error}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling payslip with ID: {PayslipId}", id);
            return StatusCode(500, new { error = "An error occurred while cancelling the payslip" });
        }
    }

    /// <summary>Generates a corrected draft to replace a cancelled payslip.</summary>
    [HttpPost("payslips/{id:int}/regenerate")]
    public async Task<ActionResult<PayslipDTO>> RegeneratePayslip(int id)
    {
        _logger.LogInformation("Regenerating payslip from ID: {PayslipId} for user {UserId}", id, User.Identity?.Name);

        try
        {
            var payslip = await _payrollService.RegeneratePayslipAsync(id);
            if (payslip == null)
                return NotFound($"Payslip with ID {id} not found");

            return Ok(payslip);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Payslip regeneration failed: {Error}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error regenerating payslip from ID: {PayslipId}", id);
            return StatusCode(500, new { error = "An error occurred while regenerating the payslip" });
        }
    }

    /// <summary>Emails a payslip to the employee, which also issues it.</summary>
    [HttpPost("payslips/{id:int}/send")]
    public async Task<ActionResult<PayslipDTO>> SendPayslip(int id, SendPayslipDTO? sendPayslipDto)
    {
        _logger.LogInformation("Sending payslip with ID: {PayslipId} for user {UserId}", id, User.Identity?.Name);

        try
        {
            var payslip = await _payrollService.SendPayslipAsync(id, sendPayslipDto?.RecipientEmails);
            if (payslip == null)
                return NotFound($"Payslip with ID {id} not found");

            return Ok(payslip);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Payslip send failed: {Error}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending payslip with ID: {PayslipId}", id);
            return StatusCode(500, new { error = "An error occurred while sending the payslip" });
        }
    }

    /// <summary>Downloads the payslip PDF.</summary>
    [HttpGet("payslips/{id:int}/pdf")]
    public async Task<IActionResult> GetPayslipPdf(int id)
    {
        try
        {
            var pdfBytes = await _pdfService.GeneratePayslipPdfAsync(id);
            var payslip = await _payrollService.GetPayslipByIdAsync(id);
            var fileName = payslip != null ? $"{payslip.PayslipNumber}.pdf" : $"Payslip-{id}.pdf";

            return File(pdfBytes, "application/pdf", fileName);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating payslip PDF for ID: {PayslipId}", id);
            return StatusCode(500, new { error = "An error occurred while generating the PDF" });
        }
    }
}
