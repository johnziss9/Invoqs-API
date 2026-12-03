using AutoMapper;
using Invoqs.API.DTOs;
using Invoqs.API.Models;

namespace Invoqs.API.Mappings;

/// <summary>
/// AutoMapper profiles for entity-DTO mapping
/// </summary>
public class MappingProfiles : Profile
{
    public MappingProfiles()
    {
        CreateCustomerMappings();
        CreateJobMappings();
        CreateInvoiceMappings();
        CreateUserMappings();
        CreateReceiptMappings();
        CreateEmployeeMappings();
        CreatePayrollMappings();
    }

    private void CreateEmployeeMappings()
    {
        // Employee Entity -> EmployeeDTO. The year-to-date totals are filled in by
        // EmployeeService after mapping, since they depend on the current calendar year.
        CreateMap<Employee, EmployeeDTO>()
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.FullName))
            .ForMember(dest => dest.TotalPayslips, opt => opt.Ignore())
            .ForMember(dest => dest.PayslipsThisYear, opt => opt.Ignore())
            .ForMember(dest => dest.YtdGross, opt => opt.Ignore())
            .ForMember(dest => dest.YtdDeductions, opt => opt.Ignore())
            .ForMember(dest => dest.YtdNet, opt => opt.Ignore())
            .ForMember(dest => dest.YtdEmployerCost, opt => opt.Ignore());

        CreateMap<Employee, EmployeeSummaryDTO>()
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.FullName));

        CreateMap<CreateEmployeeDTO, Employee>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForMember(dest => dest.Payslips, opt => opt.Ignore());

        CreateMap<UpdateEmployeeDTO, Employee>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForMember(dest => dest.Payslips, opt => opt.Ignore());
    }

    private void CreatePayrollMappings()
    {
        // Payslip Entity -> PayslipDTO, flattening the employee and run details.
        CreateMap<Payslip, PayslipDTO>()
            .ForMember(dest => dest.EmployeeName,
                opt => opt.MapFrom(src => src.Employee != null ? src.Employee.FullName : string.Empty))
            .ForMember(dest => dest.EmployeeIdCardNumber,
                opt => opt.MapFrom(src => src.Employee != null ? src.Employee.IdCardNumber : string.Empty))
            .ForMember(dest => dest.EmployeeSocialInsuranceNumber,
                opt => opt.MapFrom(src => src.Employee != null ? src.Employee.SocialInsuranceNumber : string.Empty))
            .ForMember(dest => dest.EmployeeEmail,
                opt => opt.MapFrom(src => src.Employee != null ? src.Employee.Email : null))
            .ForMember(dest => dest.PayrollRunNumber,
                opt => opt.MapFrom(src => src.PayrollRun != null ? src.PayrollRun.RunNumber : string.Empty));

        // PayrollRun Entity -> PayrollRunDTO. Run totals are calculated in PayrollService.
        CreateMap<PayrollRun, PayrollRunDTO>()
            .ForMember(dest => dest.Payslips,
                opt => opt.MapFrom(src => src.Payslips.Where(p => !p.IsDeleted)))
            .ForMember(dest => dest.PayslipCount, opt => opt.Ignore())
            .ForMember(dest => dest.TotalGross, opt => opt.Ignore())
            .ForMember(dest => dest.TotalEmployeeDeductions, opt => opt.Ignore())
            .ForMember(dest => dest.TotalNet, opt => opt.Ignore())
            .ForMember(dest => dest.TotalEmployerCost, opt => opt.Ignore());

        CreateMap<PayrollRun, PayrollRunSummaryDTO>()
            .ForMember(dest => dest.PayslipCount, opt => opt.Ignore())
            .ForMember(dest => dest.TotalGross, opt => opt.Ignore())
            .ForMember(dest => dest.TotalNet, opt => opt.Ignore())
            .ForMember(dest => dest.TotalEmployerCost, opt => opt.Ignore());
    }

    private void CreateCustomerMappings()
    {
        // CustomerEmail Entity -> CustomerEmailDTO
        CreateMap<CustomerEmail, CustomerEmailDTO>();

        // Customer Entity -> CustomerDTO
        CreateMap<Customer, CustomerDTO>()
            .ForMember(dest => dest.Emails, opt => opt.MapFrom(src => src.Emails))
            .ForMember(dest => dest.TotalJobs, opt => opt.MapFrom(src => src.Jobs.Count))
            .ForMember(dest => dest.UninvoicedJobs, opt => opt.MapFrom(src =>
                src.Jobs.Count(j => !j.IsInvoiced)))
            .ForMember(dest => dest.TotalRevenue, opt => opt.MapFrom(src =>
                src.Jobs.Sum(j => j.Price)));

        // Customer Entity -> CustomerSummaryDTO
        CreateMap<Customer, CustomerSummaryDTO>()
            .ForMember(dest => dest.Emails, opt => opt.MapFrom(src => 
                src.Emails.Select(e => e.Email).ToList()))
            .ForMember(dest => dest.TotalJobs, opt => opt.MapFrom(src => src.Jobs.Count))
            .ForMember(dest => dest.TotalRevenue, opt => opt.MapFrom(src =>
                src.Jobs.Sum(j => j.Price)));

        // CreateCustomerDTO -> Customer Entity (emails handled separately in service)
        CreateMap<CreateCustomerDTO, Customer>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForMember(dest => dest.Emails, opt => opt.Ignore())
            .ForMember(dest => dest.Jobs, opt => opt.Ignore())
            .ForMember(dest => dest.Invoices, opt => opt.Ignore());

        // UpdateCustomerDTO -> Customer Entity (emails handled separately in service)
        CreateMap<UpdateCustomerDTO, Customer>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForMember(dest => dest.Emails, opt => opt.Ignore())
            .ForMember(dest => dest.Jobs, opt => opt.Ignore())
            .ForMember(dest => dest.Invoices, opt => opt.Ignore());
    }

    private void CreateJobMappings()
    {
        // Job Entity -> JobDTO
        CreateMap<Job, JobDTO>()
            .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => src.Customer.Name))
            .ForMember(dest => dest.CustomerIsDeleted, opt => opt.MapFrom(src => src.Customer.IsDeleted))
            .ForMember(dest => dest.CustomerEmail, opt => opt.MapFrom(src => 
                src.Customer.Emails.FirstOrDefault() != null ? src.Customer.Emails.First().Email : ""))
            .ForMember(dest => dest.CustomerPhone, opt => opt.MapFrom(src => src.Customer.Phone))
            .ForMember(dest => dest.CustomerCreatedDate, opt => opt.MapFrom(src => src.Customer.CreatedDate))
            .ForMember(dest => dest.CustomerUpdatedDate, opt => opt.MapFrom(src => src.Customer.UpdatedDate));

        // Job Entity -> JobSummaryDTO
        CreateMap<Job, JobSummaryDTO>()
            .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => src.Customer.Name));

        // CreateJobDTO -> Job Entity
        CreateMap<CreateJobDTO, Job>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForMember(dest => dest.IsInvoiced, opt => opt.Ignore())
            .ForMember(dest => dest.InvoiceId, opt => opt.Ignore())
            .ForMember(dest => dest.InvoicedDate, opt => opt.Ignore())
            .ForMember(dest => dest.Customer, opt => opt.Ignore())
            .ForMember(dest => dest.Invoice, opt => opt.Ignore());

        // UpdateJobDTO -> Job Entity
        CreateMap<UpdateJobDTO, Job>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForMember(dest => dest.IsInvoiced, opt => opt.Ignore())
            .ForMember(dest => dest.InvoiceId, opt => opt.Ignore())
            .ForMember(dest => dest.InvoicedDate, opt => opt.Ignore())
            .ForMember(dest => dest.Customer, opt => opt.Ignore())
            .ForMember(dest => dest.Invoice, opt => opt.Ignore());
    }

    private void CreateInvoiceMappings()
    {
        // InvoicePayment Entity -> InvoicePaymentDTO
        CreateMap<InvoicePayment, InvoicePaymentDTO>();

        // Invoice Entity -> InvoiceDTO
        CreateMap<Invoice, InvoiceDTO>()
            .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => src.Customer.Name))
            .ForMember(dest => dest.CustomerEmail, opt => opt.MapFrom(src =>
                src.Customer.Emails.FirstOrDefault() != null ? src.Customer.Emails.First().Email : ""))
            .ForMember(dest => dest.CustomerEmails, opt => opt.MapFrom(src =>
                src.Customer.Emails.Select(e => e.Email).ToList()))
            .ForMember(dest => dest.CustomerPhone, opt => opt.MapFrom(src => src.Customer.Phone))
            .ForMember(dest => dest.CustomerIsDeleted, opt => opt.MapFrom(src => src.Customer.IsDeleted))
            .ForMember(dest => dest.CustomerCreatedDate, opt => opt.MapFrom(src => src.Customer.CreatedDate))
            .ForMember(dest => dest.CustomerUpdatedDate, opt => opt.MapFrom(src => src.Customer.UpdatedDate))
            .ForMember(dest => dest.Addresses, opt => opt.MapFrom(src =>
                src.LineItems.Where(li => li.Job != null && !string.IsNullOrWhiteSpace(li.Job.Address))
                    .Select(li => li.Job.Address).Distinct().ToList()))
            .ForMember(dest => dest.Address, opt => opt.MapFrom(src =>
                src.LineItems.Where(li => li.Job != null && !string.IsNullOrWhiteSpace(li.Job.Address))
                    .Select(li => li.Job.Address).Distinct().FirstOrDefault() ?? ""))
            .ForMember(dest => dest.LineItems, opt => opt.MapFrom(src =>
                src.LineItems.OrderBy(li => li.Job != null ? li.Job.JobDate : DateTime.MaxValue)))
            .ForMember(dest => dest.HasReceipt,
                opt => opt.MapFrom(src => src.ReceiptInvoices.Any(ri => !ri.Receipt.IsDeleted)))
            .ForMember(dest => dest.ExistingReceipts, opt => opt.MapFrom((src, dest) =>
                src.ReceiptInvoices
                    .Where(ri => !ri.Receipt.IsDeleted)
                    .Select(ri => new InvoiceReceiptRefDTO { Id = ri.Receipt.Id, ReceiptNumber = ri.Receipt.ReceiptNumber })
                    .ToList()))
            .ForMember(dest => dest.ReceiptedAmount, opt => opt.MapFrom(src =>
                src.ReceiptInvoices
                    .Where(ri => !ri.Receipt.IsDeleted)
                    .Sum(ri => ri.AllocatedAmount)))
            .ForMember(dest => dest.UnreceiptedAmount, opt => opt.MapFrom(src =>
                (src.Status == InvoiceStatus.PartiallyPaid
                    ? src.Payments.Where(p => !p.IsDeleted).Sum(p => p.Amount)
                    : src.Total)
                - src.ReceiptInvoices
                    .Where(ri => !ri.Receipt.IsDeleted)
                    .Sum(ri => ri.AllocatedAmount)))
            .ForMember(dest => dest.AmountPaid,
                opt => opt.MapFrom(src => src.Payments.Where(p => !p.IsDeleted).Sum(p => p.Amount)))
            .ForMember(dest => dest.RemainingAmount,
                opt => opt.MapFrom(src => src.Total - src.Payments.Where(p => !p.IsDeleted).Sum(p => p.Amount)))
            .ForMember(dest => dest.Payments,
                opt => opt.MapFrom(src => src.Payments.Where(p => !p.IsDeleted).OrderBy(p => p.PaymentDate)));

        // Invoice Entity -> InvoiceSummaryDTO
        CreateMap<Invoice, InvoiceSummaryDTO>()
            .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => src.Customer.Name))
            .ForMember(dest => dest.IsOverdue, opt => opt.MapFrom(src =>
                src.Status != InvoiceStatus.Paid &&
                src.Status != InvoiceStatus.Cancelled &&
                src.DueDate.HasValue &&
                DateTime.Today > src.DueDate.Value))
            .ForMember(dest => dest.Address, opt => opt.MapFrom(src => 
                src.LineItems.Where(li => li.Job != null && !string.IsNullOrWhiteSpace(li.Job.Address))
                    .Select(li => li.Job.Address).Distinct().FirstOrDefault() ?? ""));

        // InvoiceLineItem Entity -> InvoiceLineItemDTO
        CreateMap<InvoiceLineItem, InvoiceLineItemDTO>()
            .ForMember(dest => dest.JobTitle, opt => opt.MapFrom(src => src.Job.Title))
            .ForMember(dest => dest.JobType, opt => opt.MapFrom(src => src.Job.Type))
            .ForMember(dest => dest.JobAddress, opt => opt.MapFrom(src => src.Job.Address))
            .ForMember(dest => dest.JobDate, opt => opt.MapFrom(src => src.Job.JobDate));

        // CreateInvoiceDTO -> Invoice Entity (will be handled in service layer)
        CreateMap<CreateInvoiceDTO, Invoice>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.InvoiceNumber, opt => opt.Ignore())
            .ForMember(dest => dest.Subtotal, opt => opt.Ignore())
            .ForMember(dest => dest.VatAmount, opt => opt.Ignore())
            .ForMember(dest => dest.Total, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => InvoiceStatus.Draft))
            .ForMember(dest => dest.PaymentMethod, opt => opt.Ignore())
            .ForMember(dest => dest.PaymentReference, opt => opt.Ignore())
            .ForMember(dest => dest.PaymentDate, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedDate, opt => opt.Ignore())
            .ForMember(dest => dest.SentDate, opt => opt.Ignore())
            .ForMember(dest => dest.DueDate, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForMember(dest => dest.Customer, opt => opt.Ignore())
            .ForMember(dest => dest.LineItems, opt => opt.Ignore());
    }

    private void CreateUserMappings()
    {
        // User Entity -> UserDTO
        CreateMap<User, UserDTO>()
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => $"{src.FirstName} {src.LastName}".Trim()));
    }

    private void CreateReceiptMappings()
    {
        // Receipt Entity -> ReceiptDTO
        CreateMap<Receipt, ReceiptDTO>()
            .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => src.Customer.Name))
            .ForMember(dest => dest.CustomerIsDeleted, opt => opt.MapFrom(src => src.Customer.IsDeleted)) 
            .ForMember(dest => dest.CustomerEmail, opt => opt.MapFrom(src => 
                src.Customer.Emails.FirstOrDefault() != null ? src.Customer.Emails.First().Email : ""))
            .ForMember(dest => dest.CustomerEmails, opt => opt.MapFrom(src =>
                src.Customer.Emails.Select(e => e.Email).ToList()))
            .ForMember(dest => dest.CustomerPhone, opt => opt.MapFrom(src => src.Customer.Phone))
            .ForMember(dest => dest.Invoices, opt => opt.MapFrom(src => src.ReceiptInvoices));

        // Receipt Entity -> ReceiptSummaryDTO
        CreateMap<Receipt, ReceiptSummaryDTO>()
            .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => src.Customer.Name))
            .ForMember(dest => dest.InvoiceCount, opt => opt.MapFrom(src => src.ReceiptInvoices.Count));

        // ReceiptInvoice Entity -> ReceiptInvoiceDTO
        CreateMap<ReceiptInvoice, ReceiptInvoiceDTO>()
            .ForMember(dest => dest.InvoiceNumber, opt => opt.MapFrom(src => src.Invoice.InvoiceNumber))
            .ForMember(dest => dest.InvoiceDate, opt => opt.MapFrom(src => src.Invoice.CreatedDate))
            .ForMember(dest => dest.InvoiceStatus, opt => opt.MapFrom(src => src.Invoice.Status))
            .ForMember(dest => dest.Payments, opt => opt.MapFrom(src =>
                src.Invoice.Payments.Where(p => !p.IsDeleted).OrderBy(p => p.PaymentDate).ToList()))
            .ForMember(dest => dest.PaymentDate, opt => opt.MapFrom((src, dest) =>
                src.Invoice.PaymentDate ??
                src.Invoice.Payments.Where(p => !p.IsDeleted).OrderByDescending(p => p.PaymentDate).FirstOrDefault()?.PaymentDate))
            .ForMember(dest => dest.PaymentMethod, opt => opt.MapFrom((src, dest) =>
                src.Invoice.PaymentMethod ??
                src.Invoice.Payments.Where(p => !p.IsDeleted).OrderByDescending(p => p.PaymentDate).FirstOrDefault()?.PaymentMethod))
            .ForMember(dest => dest.PaymentReference, opt => opt.MapFrom((src, dest) =>
                src.Invoice.PaymentReference ??
                src.Invoice.Payments.Where(p => !p.IsDeleted).OrderByDescending(p => p.PaymentDate).FirstOrDefault()?.PaymentReference));
    }
}
