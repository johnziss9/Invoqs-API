using FluentValidation;
using Invoqs.API.Data;
using Invoqs.API.DTOs;
using Invoqs.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Invoqs.API.Validators;

public class CreateEmployeeValidator : AbstractValidator<CreateEmployeeDTO>
{
    private readonly InvoqsDbContext _context;

    public CreateEmployeeValidator(InvoqsDbContext context)
    {
        _context = context;

        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("Το όνομα είναι υποχρεωτικό")
            .Length(2, 100).WithMessage("Το όνομα πρέπει να είναι μεταξύ 2 και 100 χαρακτήρων")
            .Matches(@"^[\p{L}\s\-\.\']+$").WithMessage("Το όνομα περιέχει μη έγκυρους χαρακτήρες");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Το επώνυμο είναι υποχρεωτικό")
            .Length(2, 100).WithMessage("Το επώνυμο πρέπει να είναι μεταξύ 2 και 100 χαρακτήρων")
            .Matches(@"^[\p{L}\s\-\.\']+$").WithMessage("Το επώνυμο περιέχει μη έγκυρους χαρακτήρες");

        RuleFor(x => x.IdCardNumber)
            .NotEmpty().WithMessage("Ο αριθμός ταυτότητας (Α.Δ.Τ.) είναι υποχρεωτικός")
            .MaximumLength(50).WithMessage("Ο αριθμός ταυτότητας δεν μπορεί να υπερβαίνει τους 50 χαρακτήρες");

        RuleFor(x => x.SocialInsuranceNumber)
            .NotEmpty().WithMessage("Ο αριθμός κοινωνικών ασφαλίσεων (Α.Κ.Α.) είναι υποχρεωτικός")
            .MaximumLength(50).WithMessage("Ο Α.Κ.Α. δεν μπορεί να υπερβαίνει τους 50 χαρακτήρες")
            .MustAsync(BeUniqueSocialInsuranceNumber)
            .WithMessage("Υπάρχει ήδη υπάλληλος με αυτόν τον Α.Κ.Α.");

        RuleFor(x => x.BasicSalary)
            .GreaterThan(0m).WithMessage("Ο μικτός μισθός πρέπει να είναι μεγαλύτερος από μηδέν")
            .LessThanOrEqualTo(1_000_000m).WithMessage("Ο μικτός μισθός είναι μη ρεαλιστικά υψηλός")
            .PrecisionScale(10, 2, false).WithMessage("Ο μισθός δεν μπορεί να έχει πάνω από 2 δεκαδικά ψηφία");

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("Παρακαλώ εισάγετε έγκυρο email")
            .MaximumLength(255)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Phone)
            .MaximumLength(50)
            .When(x => !string.IsNullOrWhiteSpace(x.Phone));

        RuleFor(x => x.StartDate)
            .NotEmpty().WithMessage("Η ημερομηνία έναρξης είναι υποχρεωτική")
            .LessThanOrEqualTo(_ => DateTime.Today.AddYears(1))
            .WithMessage("Η ημερομηνία έναρξης είναι πολύ μακριά στο μέλλον");

        RuleFor(x => x.EndDate)
            .GreaterThan(x => x.StartDate)
            .WithMessage("Η ημερομηνία λήξης πρέπει να είναι μετά την ημερομηνία έναρξης")
            .When(x => x.EndDate.HasValue);
    }

    private async Task<bool> BeUniqueSocialInsuranceNumber(string number, CancellationToken ct) =>
        !await _context.Employees.AnyAsync(e => e.SocialInsuranceNumber == number, ct);
}

public class UpdateEmployeeValidator : AbstractValidator<UpdateEmployeeDTO>
{
    private readonly InvoqsDbContext _context;
    private int _employeeId;

    public UpdateEmployeeValidator(InvoqsDbContext context)
    {
        _context = context;

        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("Το όνομα είναι υποχρεωτικό")
            .Length(2, 100).WithMessage("Το όνομα πρέπει να είναι μεταξύ 2 και 100 χαρακτήρων")
            .Matches(@"^[\p{L}\s\-\.\']+$").WithMessage("Το όνομα περιέχει μη έγκυρους χαρακτήρες");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Το επώνυμο είναι υποχρεωτικό")
            .Length(2, 100).WithMessage("Το επώνυμο πρέπει να είναι μεταξύ 2 και 100 χαρακτήρων")
            .Matches(@"^[\p{L}\s\-\.\']+$").WithMessage("Το επώνυμο περιέχει μη έγκυρους χαρακτήρες");

        RuleFor(x => x.IdCardNumber)
            .NotEmpty().WithMessage("Ο αριθμός ταυτότητας (Α.Δ.Τ.) είναι υποχρεωτικός")
            .MaximumLength(50);

        RuleFor(x => x.SocialInsuranceNumber)
            .NotEmpty().WithMessage("Ο αριθμός κοινωνικών ασφαλίσεων (Α.Κ.Α.) είναι υποχρεωτικός")
            .MaximumLength(50)
            .MustAsync(BeUniqueSocialInsuranceNumber)
            .WithMessage("Υπάρχει ήδη άλλος υπάλληλος με αυτόν τον Α.Κ.Α.");

        RuleFor(x => x.BasicSalary)
            .GreaterThan(0m).WithMessage("Ο μικτός μισθός πρέπει να είναι μεγαλύτερος από μηδέν")
            .LessThanOrEqualTo(1_000_000m).WithMessage("Ο μικτός μισθός είναι μη ρεαλιστικά υψηλός")
            .PrecisionScale(10, 2, false).WithMessage("Ο μισθός δεν μπορεί να έχει πάνω από 2 δεκαδικά ψηφία");

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("Παρακαλώ εισάγετε έγκυρο email")
            .MaximumLength(255)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Phone)
            .MaximumLength(50)
            .When(x => !string.IsNullOrWhiteSpace(x.Phone));

        RuleFor(x => x.StartDate)
            .NotEmpty().WithMessage("Η ημερομηνία έναρξης είναι υποχρεωτική");

        RuleFor(x => x.EndDate)
            .GreaterThan(x => x.StartDate)
            .WithMessage("Η ημερομηνία λήξης πρέπει να είναι μετά την ημερομηνία έναρξης")
            .When(x => x.EndDate.HasValue);
    }

    /// <summary>
    /// The DTO carries no Id, so the controller supplies it before validating.
    /// </summary>
    public void SetEmployeeIdForUpdate(int employeeId) => _employeeId = employeeId;

    private async Task<bool> BeUniqueSocialInsuranceNumber(string number, CancellationToken ct) =>
        !await _context.Employees.AnyAsync(
            e => e.SocialInsuranceNumber == number && e.Id != _employeeId, ct);
}

public class CreatePayrollRunValidator : AbstractValidator<CreatePayrollRunDTO>
{
    private readonly InvoqsDbContext _context;

    public CreatePayrollRunValidator(InvoqsDbContext context)
    {
        _context = context;

        RuleFor(x => x.Year)
            .InclusiveBetween(2000, 2100).WithMessage("Μη έγκυρο έτος");

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12).WithMessage("Ο μήνας πρέπει να είναι μεταξύ 1 και 12");

        RuleFor(x => x)
            .MustAsync(NotAlreadyExist)
            .WithName("PayrollRun")
            .WithMessage("Υπάρχει ήδη μισθοδοσία για αυτόν τον μήνα")
            .MustAsync(HaveAtLeastOneActiveEmployee)
            .WithName("PayrollRun")
            .WithMessage("Δεν υπάρχουν ενεργοί υπάλληλοι για μισθοδοσία");
    }

    private async Task<bool> NotAlreadyExist(CreatePayrollRunDTO dto, CancellationToken ct) =>
        !await _context.PayrollRuns.AnyAsync(r => r.Year == dto.Year && r.Month == dto.Month, ct);

    private async Task<bool> HaveAtLeastOneActiveEmployee(CreatePayrollRunDTO dto, CancellationToken ct) =>
        await _context.Employees.AnyAsync(e => e.IsActive, ct);
}

public class UpdatePayslipValidator : AbstractValidator<UpdatePayslipDTO>
{
    private readonly InvoqsDbContext _context;
    private int _payslipId;

    public UpdatePayslipValidator(InvoqsDbContext context)
    {
        _context = context;

        RuleFor(x => x.BasicSalary)
            .GreaterThan(0m).WithMessage("Ο μικτός μισθός πρέπει να είναι μεγαλύτερος από μηδέν")
            .LessThanOrEqualTo(1_000_000m).WithMessage("Ο μικτός μισθός είναι μη ρεαλιστικά υψηλός")
            .PrecisionScale(10, 2, false).WithMessage("Ο μισθός δεν μπορεί να έχει πάνω από 2 δεκαδικά ψηφία");

        RuleFor(x => x.DaysAbsent)
            .InclusiveBetween(0, 31).WithMessage("Οι μέρες απουσίας πρέπει να είναι μεταξύ 0 και 31");

        RuleFor(x => x.TravelAllowance)
            .GreaterThanOrEqualTo(0m).WithMessage("Τα οδοιπορικά δεν μπορούν να είναι αρνητικά")
            .PrecisionScale(10, 2, false).WithMessage("Τα οδοιπορικά δεν μπορούν να έχουν πάνω από 2 δεκαδικά ψηφία");

        RuleFor(x => x)
            .MustAsync(BeInDraftStatus)
            .WithName("Payslip")
            .WithMessage("Μόνο πρόχειρες μισθοδοσίες μπορούν να τροποποιηθούν");
    }

    public void SetPayslipIdForUpdate(int payslipId) => _payslipId = payslipId;

    private async Task<bool> BeInDraftStatus(UpdatePayslipDTO dto, CancellationToken ct)
    {
        var payslip = await _context.Payslips
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == _payslipId, ct);

        return payslip != null && payslip.Status == PayslipStatus.Draft;
    }
}

public class CancelPayslipValidator : AbstractValidator<CancelPayslipDTO>
{
    public CancelPayslipValidator()
    {
        RuleFor(x => x.CancellationReason)
            .NotEmpty().WithMessage("Ο λόγος ακύρωσης είναι υποχρεωτικός")
            .MaximumLength(500).WithMessage("Ο λόγος ακύρωσης δεν μπορεί να υπερβαίνει τους 500 χαρακτήρες");

        RuleFor(x => x.CancellationNotes)
            .MaximumLength(1000)
            .When(x => !string.IsNullOrWhiteSpace(x.CancellationNotes));
    }
}
