using AutoMapper;
using Invoqs.API.Data;
using Invoqs.API.DTOs;
using Invoqs.API.Helpers;
using Invoqs.API.Interfaces;
using Invoqs.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Invoqs.API.Services;

public class PayrollService : IPayrollService
{
    private readonly InvoqsDbContext _context;
    private readonly IMapper _mapper;
    private readonly ILogger<PayrollService> _logger;
    private readonly PayrollSettings _payrollSettings;
    private readonly IPdfService _pdfService;
    private readonly IEmailService _emailService;

    public PayrollService(
        InvoqsDbContext context,
        IMapper mapper,
        ILogger<PayrollService> logger,
        IOptions<PayrollSettings> payrollSettings,
        IPdfService pdfService,
        IEmailService emailService)
    {
        _context = context;
        _mapper = mapper;
        _logger = logger;
        _payrollSettings = payrollSettings.Value;
        _pdfService = pdfService;
        _emailService = emailService;
    }

    // ---------- Runs ----------

    public async Task<IEnumerable<PayrollRunSummaryDTO>> GetAllRunsAsync()
    {
        _logger.LogInformation("Getting all payroll runs");

        try
        {
            var runs = await _context.PayrollRuns
                .Include(r => r.Payslips.Where(p => !p.IsDeleted))
                .OrderByDescending(r => r.Year)
                .ThenByDescending(r => r.Month)
                .ToListAsync();

            return runs.Select(run =>
            {
                var dto = _mapper.Map<PayrollRunSummaryDTO>(run);
                ApplyRunTotals(run, out var count, out var gross, out _, out var net, out var employerCost);
                dto.PayslipCount = count;
                dto.TotalGross = gross;
                dto.TotalNet = net;
                dto.TotalEmployerCost = employerCost;
                return dto;
            }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all payroll runs");
            throw;
        }
    }

    public async Task<PayrollRunDTO?> GetRunByIdAsync(int id)
    {
        _logger.LogInformation("Getting payroll run with ID: {RunId}", id);

        try
        {
            var run = await _context.PayrollRuns
                .Include(r => r.Payslips.Where(p => !p.IsDeleted))
                    .ThenInclude(p => p.Employee)
                .FirstOrDefaultAsync(r => r.Id == id);

            return run == null ? null : MapRunWithTotals(run);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payroll run with ID: {RunId}", id);
            throw;
        }
    }

    public async Task<PayrollRunDTO> CreateRunAsync(CreatePayrollRunDTO createDTO)
    {
        _logger.LogInformation("Creating payroll run for {Month}/{Year}", createDTO.Month, createDTO.Year);

        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var exists = await _context.PayrollRuns
                .AnyAsync(r => r.Year == createDTO.Year && r.Month == createDTO.Month);

            if (exists)
                throw new InvalidOperationException(
                    $"Υπάρχει ήδη μισθοδοσία για {GreekMonths.Name(createDTO.Month)} {createDTO.Year}");

            var employees = await _context.Employees
                .Where(e => e.IsActive)
                .OrderBy(e => e.LastName)
                .ThenBy(e => e.FirstName)
                .ToListAsync();

            if (!employees.Any())
                throw new InvalidOperationException("Δεν υπάρχουν ενεργοί υπάλληλοι για μισθοδοσία");

            var run = new PayrollRun
            {
                RunNumber = await GenerateRunNumberAsync(createDTO.Year),
                Year = createDTO.Year,
                Month = createDTO.Month,
                Notes = createDTO.Notes,
                CreatedDate = DateTime.UtcNow
            };

            _context.PayrollRuns.Add(run);
            await _context.SaveChangesAsync();

            var nextSequence = await GetNextPayslipSequenceAsync(createDTO.Year);

            foreach (var employee in employees)
            {
                var payslip = BuildPayslip(employee, run, employee.BasicSalary, 0, 0m);
                payslip.PayslipNumber = PayslipNumberGenerator.Generate(nextSequence++, new DateTime(createDTO.Year, 1, 1));
                _context.Payslips.Add(payslip);
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation("Created payroll run {RunNumber} with {Count} payslips", run.RunNumber, employees.Count);

            return (await GetRunByIdAsync(run.Id))!;
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error creating payroll run for {Month}/{Year}", createDTO.Month, createDTO.Year);
            throw;
        }
    }

    public async Task<bool> DeleteRunAsync(int id)
    {
        _logger.LogInformation("Deleting payroll run with ID: {RunId}", id);

        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var run = await _context.PayrollRuns
                .Include(r => r.Payslips.Where(p => !p.IsDeleted))
                .FirstOrDefaultAsync(r => r.Id == id);

            if (run == null)
            {
                _logger.LogWarning("Payroll run with ID {RunId} not found for deletion", id);
                return false;
            }

            // Once anything has been handed to an employee the run is a record of what was paid.
            var issued = run.Payslips.Count(p => p.Status == PayslipStatus.Issued);
            if (issued > 0)
                throw new InvalidOperationException(
                    $"Η μισθοδοσία περιέχει {issued} εκδομένες μισθοδοσίες και δεν μπορεί να διαγραφεί");

            foreach (var payslip in run.Payslips)
            {
                payslip.IsDeleted = true;
                payslip.UpdatedDate = DateTime.UtcNow;
            }

            run.IsDeleted = true;
            run.UpdatedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation("Deleted payroll run with ID: {RunId}", id);
            return true;
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error deleting payroll run with ID: {RunId}", id);
            throw;
        }
    }

    // ---------- Payslips ----------

    public async Task<PayslipDTO?> GetPayslipByIdAsync(int id)
    {
        _logger.LogInformation("Getting payslip with ID: {PayslipId}", id);

        try
        {
            var payslip = await _context.Payslips
                .Include(p => p.Employee)
                .Include(p => p.PayrollRun)
                .FirstOrDefaultAsync(p => p.Id == id);

            return payslip == null ? null : _mapper.Map<PayslipDTO>(payslip);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payslip with ID: {PayslipId}", id);
            throw;
        }
    }

    public async Task<PayslipDTO?> UpdatePayslipAsync(int id, UpdatePayslipDTO updateDTO)
    {
        _logger.LogInformation("Updating payslip with ID: {PayslipId}", id);

        try
        {
            var payslip = await _context.Payslips
                .Include(p => p.Employee)
                .Include(p => p.PayrollRun)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (payslip == null)
            {
                _logger.LogWarning("Payslip with ID {PayslipId} not found for update", id);
                return null;
            }

            if (payslip.Status != PayslipStatus.Draft)
                throw new InvalidOperationException(
                    "Μόνο πρόχειρες μισθοδοσίες μπορούν να τροποποιηθούν. Ακυρώστε την και δημιουργήστε νέα.");

            ApplyFigures(payslip, updateDTO.BasicSalary, updateDTO.DaysAbsent, updateDTO.TravelAllowance);
            payslip.UpdatedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return _mapper.Map<PayslipDTO>(payslip);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating payslip with ID: {PayslipId}", id);
            throw;
        }
    }

    public async Task<PayslipDTO?> IssuePayslipAsync(int id)
    {
        _logger.LogInformation("Issuing payslip with ID: {PayslipId}", id);

        try
        {
            var payslip = await _context.Payslips
                .Include(p => p.Employee)
                .Include(p => p.PayrollRun)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (payslip == null) return null;

            if (payslip.Status == PayslipStatus.Cancelled)
                throw new InvalidOperationException("Η μισθοδοσία έχει ακυρωθεί και δεν μπορεί να εκδοθεί");

            if (payslip.Status == PayslipStatus.Issued)
                return _mapper.Map<PayslipDTO>(payslip);

            payslip.Status = PayslipStatus.Issued;
            payslip.IssuedDate = DateTime.UtcNow;
            payslip.UpdatedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return _mapper.Map<PayslipDTO>(payslip);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error issuing payslip with ID: {PayslipId}", id);
            throw;
        }
    }

    public async Task<PayslipDTO?> CancelPayslipAsync(int id, CancelPayslipDTO cancelDTO)
    {
        _logger.LogInformation("Cancelling payslip with ID: {PayslipId}", id);

        try
        {
            var payslip = await _context.Payslips
                .Include(p => p.Employee)
                .Include(p => p.PayrollRun)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (payslip == null) return null;

            if (payslip.Status == PayslipStatus.Cancelled)
                throw new InvalidOperationException("Η μισθοδοσία έχει ήδη ακυρωθεί");

            payslip.Status = PayslipStatus.Cancelled;
            payslip.CancelledDate = DateTime.UtcNow;
            payslip.CancellationReason = cancelDTO.CancellationReason;
            payslip.CancellationNotes = cancelDTO.CancellationNotes;
            payslip.UpdatedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return _mapper.Map<PayslipDTO>(payslip);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling payslip with ID: {PayslipId}", id);
            throw;
        }
    }

    public async Task<PayslipDTO?> RegeneratePayslipAsync(int cancelledPayslipId)
    {
        _logger.LogInformation("Regenerating payslip from cancelled ID: {PayslipId}", cancelledPayslipId);

        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var cancelled = await _context.Payslips
                .Include(p => p.Employee)
                .Include(p => p.PayrollRun)
                .FirstOrDefaultAsync(p => p.Id == cancelledPayslipId);

            if (cancelled == null) return null;

            if (cancelled.Status != PayslipStatus.Cancelled)
                throw new InvalidOperationException(
                    "Μόνο ακυρωμένες μισθοδοσίες μπορούν να αναδημιουργηθούν");

            // The replacement picks up the employee's current salary, which is the usual reason a
            // payslip gets cancelled in the first place.
            var replacement = BuildPayslip(
                cancelled.Employee,
                cancelled.PayrollRun,
                cancelled.Employee.BasicSalary,
                cancelled.DaysAbsent,
                cancelled.TravelAllowance);

            var sequence = await GetNextPayslipSequenceAsync(cancelled.Year);
            replacement.PayslipNumber = PayslipNumberGenerator.Generate(sequence, new DateTime(cancelled.Year, 1, 1));

            _context.Payslips.Add(replacement);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation("Regenerated payslip {PayslipNumber} replacing {OldNumber}",
                replacement.PayslipNumber, cancelled.PayslipNumber);

            return await GetPayslipByIdAsync(replacement.Id);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error regenerating payslip from ID: {PayslipId}", cancelledPayslipId);
            throw;
        }
    }

    public async Task<PayslipDTO?> SendPayslipAsync(int id, List<string>? recipientEmails = null)
    {
        _logger.LogInformation("Sending payslip with ID: {PayslipId}", id);

        try
        {
            var payslip = await _context.Payslips
                .Include(p => p.Employee)
                .Include(p => p.PayrollRun)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (payslip == null) return null;

            if (payslip.Status == PayslipStatus.Cancelled)
                throw new InvalidOperationException("Η μισθοδοσία έχει ακυρωθεί και δεν μπορεί να σταλεί");

            // A draft is still editable, so it must be issued before it can go to the employee.
            // Sending used to issue it implicitly; it is now an explicit step, so that nothing
            // whose figures can still change ever reaches them.
            if (payslip.Status == PayslipStatus.Draft)
                throw new InvalidOperationException(
                    "Η μισθοδοσία είναι πρόχειρη. Εκδώστε την πρώτα για να σταλεί στον υπάλληλο.");

            var recipients = recipientEmails?.Where(e => !string.IsNullOrWhiteSpace(e)).ToList();
            if (recipients == null || !recipients.Any())
            {
                if (string.IsNullOrWhiteSpace(payslip.Employee.Email))
                    throw new InvalidOperationException("Ο υπάλληλος δεν έχει καταχωρημένο email");

                recipients = new List<string> { payslip.Employee.Email! };
            }

            var pdfData = await _pdfService.GeneratePayslipPdfAsync(id);
            var dto = _mapper.Map<PayslipDTO>(payslip);

            var emailResult = await _emailService.SendPayslipEmailAsync(dto, pdfData, recipients);
            if (!emailResult.Success)
                throw new InvalidOperationException(
                    $"Η αποστολή email απέτυχε: {emailResult.ErrorMessage}");

            payslip.IsSent = true;
            payslip.SentDate = DateTime.UtcNow;
            payslip.UpdatedDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return _mapper.Map<PayslipDTO>(payslip);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending payslip with ID: {PayslipId}", id);
            throw;
        }
    }

    // ---------- Internals ----------

    private Payslip BuildPayslip(Employee employee, PayrollRun run, decimal basicSalary, int daysAbsent, decimal travelAllowance)
    {
        var payslip = new Payslip
        {
            PayrollRunId = run.Id,
            PayrollRun = run,
            EmployeeId = employee.Id,
            Employee = employee,
            Year = run.Year,
            Month = run.Month,
            Status = PayslipStatus.Draft,
            CreatedDate = DateTime.UtcNow
        };

        ApplyFigures(payslip, basicSalary, daysAbsent, travelAllowance);
        return payslip;
    }

    /// <summary>
    /// Runs the calculation and copies both the resulting amounts and the rates that produced them
    /// onto the payslip, so it never has to be recalculated and never changes when rates do.
    /// </summary>
    private void ApplyFigures(Payslip payslip, decimal basicSalary, int daysAbsent, decimal travelAllowance)
    {
        var figures = PayrollCalculator.Calculate(basicSalary, _payrollSettings, travelAllowance);

        payslip.BasicSalary = figures.BasicSalary;
        payslip.DaysAbsent = daysAbsent;
        payslip.TravelAllowance = figures.TravelAllowance;
        payslip.ContributionBase = figures.ContributionBase;

        payslip.HolidayFund = figures.HolidayFund;
        payslip.SocialInsuranceEmployer = figures.SocialInsuranceEmployer;
        payslip.GhsEmployer = figures.GhsEmployer;
        payslip.SocialCohesion = figures.SocialCohesion;
        payslip.Redundancy = figures.Redundancy;
        payslip.IndustrialTraining = figures.IndustrialTraining;
        payslip.TotalEmployerContributions = figures.TotalEmployerContributions;

        payslip.SocialInsuranceEmployee = figures.SocialInsuranceEmployee;
        payslip.GhsEmployee = figures.GhsEmployee;
        payslip.IncomeTax = figures.IncomeTax;
        payslip.TotalEmployeeDeductions = figures.TotalEmployeeDeductions;

        payslip.NetPay = figures.NetPay;
        payslip.TotalPayable = figures.TotalPayable;

        payslip.HolidayFundRate = _payrollSettings.HolidayFundRate;
        payslip.SocialInsuranceEmployerRate = _payrollSettings.SocialInsuranceEmployerRate;
        payslip.GhsEmployerRate = _payrollSettings.GhsEmployerRate;
        payslip.SocialCohesionRate = _payrollSettings.SocialCohesionRate;
        payslip.RedundancyRate = _payrollSettings.RedundancyRate;
        payslip.IndustrialTrainingRate = _payrollSettings.IndustrialTrainingRate;
        payslip.SocialInsuranceEmployeeRate = _payrollSettings.SocialInsuranceEmployeeRate;
        payslip.GhsEmployeeRate = _payrollSettings.GhsEmployeeRate;
    }

    private PayrollRunDTO MapRunWithTotals(PayrollRun run)
    {
        var dto = _mapper.Map<PayrollRunDTO>(run);
        ApplyRunTotals(run, out var count, out var gross, out var deductions, out var net, out var employerCost);
        dto.PayslipCount = count;
        dto.TotalGross = gross;
        dto.TotalEmployeeDeductions = deductions;
        dto.TotalNet = net;
        dto.TotalEmployerCost = employerCost;
        return dto;
    }

    /// <summary>
    /// Run totals exclude cancelled payslips, which represent pay that was superseded.
    /// </summary>
    private static void ApplyRunTotals(
        PayrollRun run,
        out int count,
        out decimal gross,
        out decimal deductions,
        out decimal net,
        out decimal employerCost)
    {
        var payslips = run.Payslips
            .Where(p => !p.IsDeleted && p.Status != PayslipStatus.Cancelled)
            .ToList();

        count = payslips.Count;
        gross = payslips.Sum(p => p.BasicSalary);
        deductions = payslips.Sum(p => p.TotalEmployeeDeductions);
        net = payslips.Sum(p => p.NetPay);
        employerCost = payslips.Sum(p => p.TotalEmployerContributions);
    }

    private async Task<string> GenerateRunNumberAsync(int year)
    {
        // Filtered in memory rather than in SQL to avoid EF translation issues, matching how
        // receipts and statements generate their numbers.
        var runNumbers = await _context.PayrollRuns
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Select(r => r.RunNumber)
            .ToListAsync();

        var prefix = $"PR-{year}-";
        var maxSequence = runNumbers
            .Where(n => !string.IsNullOrEmpty(n) && n.StartsWith(prefix))
            .Select(PayrollRunNumberGenerator.GetSequenceFromRunNumber)
            .DefaultIfEmpty(0)
            .Max();

        return PayrollRunNumberGenerator.Generate(maxSequence + 1, new DateTime(year, 1, 1));
    }

    private async Task<int> GetNextPayslipSequenceAsync(int year)
    {
        var payslipNumbers = await _context.Payslips
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Select(p => p.PayslipNumber)
            .ToListAsync();

        var prefix = $"PS-{year}-";
        var maxSequence = payslipNumbers
            .Where(n => !string.IsNullOrEmpty(n) && n.StartsWith(prefix))
            .Select(PayslipNumberGenerator.GetSequenceFromPayslipNumber)
            .DefaultIfEmpty(0)
            .Max();

        return maxSequence + 1;
    }
}
