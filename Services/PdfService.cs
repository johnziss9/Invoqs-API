using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Invoqs.API.Interfaces;
using Invoqs.API.DTOs;
using Invoqs.API.Data;
using Microsoft.EntityFrameworkCore;
using Invoqs.API.Models;

namespace Invoqs.API.Services;

public class PdfService : IPdfService
{
    private readonly InvoqsDbContext _context;
    private readonly ILogger<PdfService> _logger;

    public PdfService(InvoqsDbContext context, ILogger<PdfService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<byte[]> GenerateInvoicePdfAsync(int invoiceId)
    {
        _logger.LogInformation("Generating PDF for invoice ID: {InvoiceId}", invoiceId);

        try
        {
            // Fetch invoice data directly from database
            var invoiceEntity = await _context.Invoices
                .Include(i => i.Customer)
                    .ThenInclude(c => c.Emails)
                .Include(i => i.LineItems)
                    .ThenInclude(li => li.Job)
                .FirstOrDefaultAsync(i => i.Id == invoiceId && !i.IsDeleted);

            if (invoiceEntity == null)
            {
                throw new InvalidOperationException($"Invoice with ID {invoiceId} not found");
            }

            // Map to DTO for PDF generation
            var invoice = new InvoiceDTO
            {
                Id = invoiceEntity.Id,
                InvoiceNumber = invoiceEntity.InvoiceNumber,
                CustomerId = invoiceEntity.CustomerId,
                CustomerName = invoiceEntity.Customer.Name,
                CustomerEmail = invoiceEntity.Customer.Emails.FirstOrDefault()?.Email ?? "",
                CustomerPhone = invoiceEntity.Customer.Phone ?? "",
                Subtotal = invoiceEntity.Subtotal,
                VatRate = invoiceEntity.VatRate,
                VatAmount = invoiceEntity.VatAmount,
                Total = invoiceEntity.Total,
                Status = invoiceEntity.Status,
                PaymentTermsDays = invoiceEntity.PaymentTermsDays,
                Notes = invoiceEntity.Notes,
                CreatedDate = invoiceEntity.CreatedDate,
                DueDate = invoiceEntity.DueDate,
                LineItems = invoiceEntity.LineItems
                    .OrderBy(li => li.Job != null ? li.Job.JobDate : DateTime.MaxValue)
                    .Select(li => new InvoiceLineItemDTO
                    {
                        Id = li.Id,
                        InvoiceId = li.InvoiceId,
                        JobId = li.JobId,
                        Description = li.Description,
                        Quantity = li.Quantity,
                        UnitPrice = li.UnitPrice,
                        LineTotal = li.LineTotal,
                        JobTitle = li.Job?.Title ?? "",
                        JobType = li.Job?.Type ?? JobType.SkipRental,
                        JobAddress = li.Job?.Address ?? "",
                        JobDate = li.Job?.JobDate
                    }).ToList()
            };

            // Generate PDF using QuestPDF
            var pdfBytes = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                    page.Header().Element(ComposeHeader);
                    page.Content().Element(container => ComposeContent(container, invoice));
                    page.Footer().Column(footerColumn =>
                    {
                        // Signature Section
                        footerColumn.Item().Row(row =>
                        {
                            // Issuer signature (left)
                            row.RelativeItem().Column(col =>
                            {
                                col.Item().Text("ΕΚΔΟΤΗΣ").FontSize(10).SemiBold();
                                col.Item().PaddingTop(15).Text("A. SAVVA SERVICES COMPANY LTD").FontSize(9);
                                col.Item().PaddingTop(2).LineHorizontal(1).LineColor(Colors.Grey.Medium);
                                col.Item().PaddingTop(2).Text("ISSUED BY").FontSize(8).FontColor(Colors.Grey.Medium);
                            });

                            // Spacing between signatures
                            row.ConstantItem(50);

                            // Recipient signature (right)
                            row.RelativeItem().Column(col =>
                            {
                                col.Item().Text("ΠΑΡΑΛΗΠΤΗΣ").FontSize(10).SemiBold();
                                col.Item().PaddingTop(15).Text(" ").FontSize(9);
                                col.Item().PaddingTop(2).LineHorizontal(1).LineColor(Colors.Grey.Medium);
                                col.Item().PaddingTop(2).Text("RECEIVED BY").FontSize(8).FontColor(Colors.Grey.Medium);
                            });
                        });

                        // Page numbers
                        footerColumn.Item().PaddingTop(10).AlignCenter().Text(x =>
                        {
                            x.Span("Σελίδα ");
                            x.CurrentPageNumber();
                            x.Span(" από ");
                            x.TotalPages();
                        });
                    });
                });
            }).GeneratePdf();

            _logger.LogInformation("Successfully generated PDF for invoice: {InvoiceNumber}", invoice.InvoiceNumber);
            return pdfBytes;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating PDF for invoice ID: {InvoiceId}", invoiceId);
            throw;
        }
    }

    private void ComposeHeader(IContainer container)
    {
        container.Row(row =>
        {
            row.RelativeItem(2).Column(column =>
            {
                column.Item().Height(60).Image("wwwroot/images/company_logo.jpeg");
                column.Item().PaddingTop(5).Text("A. SAVVA SERVICES COMPANY LTD").FontSize(9).SemiBold();
                column.Item().PaddingTop(5).Text("Ανδρέα Παναγίδη, 5").FontSize(9);
                column.Item().Text("Αραδίππου, 7103, Λάρνακα, Κύπρος").FontSize(9);
                column.Item().Text("Phone: +357 99576190").FontSize(9);
                column.Item().Text("Email: antreasforklift@gmail.com").FontSize(9);
                column.Item().Text("VAT: CY60172438U").FontSize(9);
            });

            row.RelativeItem(1).AlignRight().Column(column =>
            {
                column.Item().AlignRight().Text("ΤΙΜΟΛΟΓΙΟ").FontSize(16).SemiBold();
            });
        });
    }

    private void ComposeContent(IContainer container, InvoiceDTO invoice)
    {
        container.PaddingVertical(20).Column(column =>
        {
            column.Spacing(15);

            // Invoice Details Section
            column.Item().Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text("Πληρωτέος:").SemiBold();
                    col.Item().Text(invoice.CustomerName).FontSize(10);
                    col.Item().Text(invoice.CustomerEmail ?? "Μ/Δ").FontSize(9);
                    col.Item().Text(invoice.CustomerPhone ?? "Μ/Δ").FontSize(9);
                });

                row.RelativeItem().AlignRight().Column(col =>
                {
                    col.Item().Row(r =>
                    {
                        r.AutoItem().Width(100).Text("Αριθμός Τιμολογίου:").SemiBold();
                        r.AutoItem().Text(invoice.InvoiceNumber);
                    });
                    col.Item().Row(r =>
                    {
                        r.AutoItem().Width(100).Text("Ημερομηνία Τιμολογίου:").SemiBold();
                        r.AutoItem().Text(invoice.CreatedDate.ToString("dd MMM yyyy"));
                    });
                    col.Item().Row(r =>
                    {
                        r.AutoItem().Width(100).Text("Ημερομηνία Λήξης:").SemiBold();
                        r.AutoItem().Text(invoice.DueDate?.ToString("dd MMM yyyy") ?? "Μ/Δ");
                    });
                });
            });

            // Line Items Table
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2.5f); // Description
                    columns.RelativeColumn(2);    // Address
                    columns.RelativeColumn(0.8f); // Date
                    columns.RelativeColumn(1);    // Total
                });

                // Header
                table.Header(header =>
                {
                    header.Cell().Element(CellStyle).Text("Περιγραφή").SemiBold();
                    header.Cell().Element(CellStyle).Text("Διεύθυνση").SemiBold();
                    header.Cell().Element(CellStyle).Text("Ημ/νία").SemiBold();
                    header.Cell().Element(CellStyle).AlignRight().Text("Ποσό").SemiBold();

                    static IContainer CellStyle(IContainer container)
                    {
                        return container.DefaultTextStyle(x => x.SemiBold()).PaddingVertical(5)
                            .BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
                    }
                });

                // Line Items
                foreach (var item in invoice.LineItems)
                {
                    var address = item.JobAddress ?? "Μ/Δ";
                    var truncatedAddress = address.Length > 40 ? address.Substring(0, 37) + "..." : address;

                    table.Cell().Element(CellStyle).Text(item.Description ?? "Μ/Δ");
                    table.Cell().Element(CellStyle).Text(truncatedAddress);
                    table.Cell().Element(CellStyle).Text(item.JobDate?.ToString("dd/MM/yy") ?? "Μ/Δ");
                    table.Cell().Element(CellStyle).AlignRight().Text($"€{item.LineTotal:N2}");

                    static IContainer CellStyle(IContainer container)
                    {
                        return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten3)
                            .PaddingVertical(5);
                    }
                }
            });

            // Totals Section
            column.Item().AlignRight().Column(totalsColumn =>
            {
                totalsColumn.Item().Row(row =>
                {
                    row.AutoItem().Width(100).Text("Υποσύνολο:").SemiBold();
                    row.AutoItem().Text($"€{invoice.Subtotal:N2}");
                });
                totalsColumn.Item().Row(row =>
                {
                    row.AutoItem().Width(100).Text($"ΦΠΑ ({invoice.VatRate}%):").SemiBold();
                    row.AutoItem().Text($"€{invoice.VatAmount:N2}");
                });
                totalsColumn.Item().Row(row =>
                {
                    row.AutoItem().Width(100).Text("Σύνολο:").FontSize(14).SemiBold();
                    row.AutoItem().Text($"€{invoice.Total:N2}").FontSize(14).SemiBold();
                });
            });

            // Notes Section
            if (!string.IsNullOrWhiteSpace(invoice.Notes))
            {
                column.Item().PaddingTop(20).Column(notesColumn =>
                {
                    notesColumn.Item().Text("Σημειώσεις:").SemiBold();
                    notesColumn.Item().Text(invoice.Notes).FontSize(9);
                });
            }

            // Payment Terms
            column.Item().PaddingTop(20).Column(termsColumn =>
            {
                termsColumn.Item().Text("Όροι Πληρωμής:").SemiBold();
                termsColumn.Item().Text($"Πληρωμή εντός {invoice.PaymentTermsDays} ημερών").FontSize(9);
                termsColumn.Item().PaddingTop(5).Text("Στοιχεία Τράπεζας:").SemiBold();
                termsColumn.Item().Text("A. SAVVA SERVICES COMPANY LTD").FontSize(9);
                termsColumn.Item().Text("Τράπεζα: Eurobank").FontSize(9);
                termsColumn.Item().Text("IBAN: CY39 0050 0349 0003 4901 H993 7001").FontSize(9);
                termsColumn.Item().Text("Swift: HEBACY2N").FontSize(9);
                termsColumn.Item().Text("Αριθμός Λογαριασμού: 349-01-H99370-01").FontSize(9);
            });
        });
    }

    // Generate Receipt PDF with multiple invoices
    public async Task<byte[]> GenerateReceiptPdfAsync(int receiptId, string userFirstName, string userLastName)
    {
        try
        {
            // Fetch receipt data directly from database
            var receiptEntity = await _context.Receipts
                .Include(r => r.Customer)
                    .ThenInclude(c => c.Emails)
                .Include(r => r.ReceiptInvoices)
                    .ThenInclude(ri => ri.Invoice)
                        .ThenInclude(i => i.Payments)
                .FirstOrDefaultAsync(r => r.Id == receiptId && !r.IsDeleted);

            if (receiptEntity == null)
            {
                throw new InvalidOperationException($"Receipt with ID {receiptId} not found");
            }

            // Map to DTO for PDF generation
            var receipt = new ReceiptDTO
            {
                Id = receiptEntity.Id,
                ReceiptNumber = receiptEntity.ReceiptNumber,
                CustomerId = receiptEntity.CustomerId,
                CustomerName = receiptEntity.Customer.Name,
                CustomerEmail = receiptEntity.Customer.Emails.FirstOrDefault()?.Email ?? "",
                CustomerPhone = receiptEntity.Customer.Phone ?? "",
                CustomerVatNumber = receiptEntity.Customer.VatNumber,
                TotalAmount = receiptEntity.TotalAmount,
                DiscountAmount = receiptEntity.DiscountAmount,
                CreatedDate = receiptEntity.CreatedDate,
                IsSent = receiptEntity.IsSent,
                SentDate = receiptEntity.SentDate,
                Invoices = receiptEntity.ReceiptInvoices.Select(ri => new ReceiptInvoiceDTO
                {
                    InvoiceId = ri.InvoiceId,
                    InvoiceNumber = ri.Invoice.InvoiceNumber,
                    InvoiceDate = ri.Invoice.CreatedDate,
                    AllocatedAmount = ri.AllocatedAmount,
                    PaymentDate = ri.Invoice.PaymentDate,
                    PaymentMethod = ri.Invoice.PaymentMethod,
                    PaymentReference = ri.Invoice.PaymentReference
                }).ToList()
            };

            var userFullName = $"{userFirstName} {userLastName}".Trim();
            if (string.IsNullOrWhiteSpace(userFullName))
                userFullName = "Unknown User";

            var pdfBytes = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                    page.Header().Element(ComposeReceiptHeader);
                    page.Content().Element(container => ComposeReceiptContent(container, receipt, receiptEntity));
                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span($"Εκδόθηκε από: {userFullName} • ");
                        x.Span(DateTime.UtcNow.ToString("dd/MM/yy HH:mm"));
                    });
                });
            }).GeneratePdf();

            return pdfBytes;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating receipt PDF for receipt ID: {ReceiptId}", receiptId);
            throw;
        }
    }

    private void ComposeReceiptHeader(IContainer container)
    {
        container.Row(row =>
        {
            row.RelativeItem().Column(column =>
            {
                column.Item().Height(60).Image("wwwroot/images/company_logo.jpeg");
                column.Item().PaddingTop(5).Text("A. SAVVA SERVICES COMPANY LTD").FontSize(8).SemiBold();
                column.Item().PaddingTop(5).Text("Ανδρέα Παναγίδη, 5").FontSize(8);
                column.Item().Text("Αραδίππου, 7103, Λάρνακα, Κύπρος").FontSize(8);
                column.Item().Text("Phone: +357 99576190").FontSize(8);
                column.Item().Text("Email: antreasforklift@gmail.com").FontSize(8);
                column.Item().Text("VAT: CY60172438U").FontSize(8);
            });
        });
    }

    private void ComposeReceiptContent(IContainer container, ReceiptDTO receipt, Receipt receiptEntity)
    {
        container.PaddingVertical(20).Column(column =>
        {
            column.Spacing(15);

            // Receipt Title
            column.Item().AlignCenter().Text("Απόδειξη").FontSize(28).SemiBold();

            // Receipt Details
            column.Item().Row(row =>
            {
                // Left - Customer info
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text(receipt.CustomerName).FontSize(11).SemiBold();
                    col.Item().Text(receipt.CustomerPhone ?? "").FontSize(9);
                    col.Item().Text(receipt.CustomerEmail ?? "").FontSize(9);
                });

                // Right - Receipt info
                row.RelativeItem().AlignRight().Column(col =>
                {
                    col.Item().Row(r =>
                    {
                        r.AutoItem().Width(120).Text("Αριθμός Απόδειξης.:").SemiBold();
                        r.AutoItem().Text(receipt.ReceiptNumber);
                    });
                    col.Item().Row(r =>
                    {
                        r.AutoItem().Width(120).Text("Ημερομηνία Απόδειξης:").SemiBold();
                        r.AutoItem().Text(receipt.CreatedDate.ToString("dd/MM/yy"));
                    });
                    if (!string.IsNullOrWhiteSpace(receipt.CustomerVatNumber))
                    {
                        col.Item().Row(r =>
                        {
                            r.AutoItem().Width(120).Text("Αριθμός ΦΠΑ:").SemiBold();
                            r.AutoItem().Text(receipt.CustomerVatNumber);
                        });
                    }
                });
            });

            column.Item().PaddingTop(10).LineHorizontal(1).LineColor(Colors.Grey.Medium);

            // Transfer Analysis
            column.Item().PaddingTop(15).Text("Ανάλυση Μεταφοράς").FontSize(12).SemiBold();

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(80);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(1);
                });

                table.Header(header =>
                {
                    header.Cell().Element(CellStyle).Text("#").SemiBold();
                    header.Cell().Element(CellStyle).Text("Ημερομηνία Μεταφοράς").SemiBold();
                    header.Cell().Element(CellStyle).Text("Στοιχεία Πληρωμής").SemiBold();
                    header.Cell().Element(CellStyle).AlignRight().Text("Ποσό").SemiBold();

                    static IContainer CellStyle(IContainer container)
                    {
                        return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5);
                    }
                });

                table.Cell().Element(CellStyle).Text("1");
                table.Cell().Element(CellStyle).Text(receipt.CreatedDate.ToString("dd/MM/yy"));
                table.Cell().Element(CellStyle).Text("Πληρωμή Ληφθείσα");
                table.Cell().Element(CellStyle).AlignRight().Text($"€ {(receipt.TotalAmount - receipt.DiscountAmount):N2}");

                static IContainer CellStyle(IContainer container)
                {
                    return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).PaddingVertical(5);
                }
            });

            // Payment Summary
            column.Item().PaddingTop(10).AlignRight().Column(summaryColumn =>
            {
                summaryColumn.Item().Text("Ανάλυση Πληρωμής").FontSize(11).SemiBold();

                // Group invoices by payment method and sum allocated amounts
                var paymentsByMethod = receipt.Invoices
                    .GroupBy(i => i.PaymentMethod ?? "Μ/Δ")
                    .Select(g => new { Method = g.Key, Total = g.Sum(i => i.AllocatedAmount) })
                    .OrderByDescending(x => x.Total)
                    .ToList();

                // Display each payment method with its total
                foreach (var payment in paymentsByMethod)
                {
                    summaryColumn.Item().Row(row =>
                    {
                        row.AutoItem().Width(100).Text(TranslatePaymentMethod(payment.Method));
                        row.AutoItem().Text($"€ {payment.Total:N2}");
                    });
                }

                // Total payment row
                summaryColumn.Item().Row(row =>
                {
                    row.AutoItem().Width(100).Text("Σύνολο Πληρωμής").FontSize(11).SemiBold();
                    row.AutoItem().Text($"€ {(receipt.TotalAmount - receipt.DiscountAmount):N2}").FontSize(11).SemiBold();
                });
            });

            column.Item().PaddingTop(20).LineHorizontal(1).LineColor(Colors.Grey.Medium);

            // Invoices Paid
            column.Item().PaddingTop(15).Text("Τιμολόγια που Πληρώθηκαν").FontSize(12).SemiBold();

            try
            {
                _logger.LogInformation("About to render invoice table with {Count} invoices", receipt.Invoices?.Count ?? 0);

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(40);   // #
                        columns.RelativeColumn(1);    // Invoice Date
                        columns.RelativeColumn(2);    // Invoice Number
                        columns.RelativeColumn(1);    // Payment Date
                        columns.RelativeColumn(1.5f); // Payment Method
                        columns.RelativeColumn(1);    // Amount
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(CellStyle).Text("#").SemiBold();
                        header.Cell().Element(CellStyle).Text("Ημερομηνία Τιμολογίου").SemiBold();
                        header.Cell().Element(CellStyle).Text("Αριθμός Τιμολογίου").SemiBold();
                        header.Cell().Element(CellStyle).Text("Ημερομηνία Πληρωμής").SemiBold();
                        header.Cell().Element(CellStyle).Text("Μέθοδος Πληρωμής").SemiBold();
                        header.Cell().Element(CellStyle).AlignRight().Text("Ποσό").SemiBold();

                        static IContainer CellStyle(IContainer container)
                        {
                            return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5);
                        }
                    });

                    if (receipt.Invoices == null || !receipt.Invoices.Any())
                    {
                        _logger.LogWarning("No invoices to render in table!");
                        table.Cell().ColumnSpan(6).Text("Δεν βρέθηκαν τιμολόγια").Italic();
                    }
                    else
                    {
                        int rowNum = 1;
                        foreach (var invoice in receipt.Invoices)
                        {
                            _logger.LogInformation("Rendering row {RowNum}: Invoice {InvoiceNumber}, Date: {Date}, Amount: {Amount}",
                                rowNum, invoice.InvoiceNumber ?? "NULL", invoice.InvoiceDate, invoice.AllocatedAmount);

                            table.Cell().Element(CellStyle).Text(rowNum.ToString());
                            table.Cell().Element(CellStyle).Text(invoice.InvoiceDate.ToString("dd/MM/yy"));
                            table.Cell().Element(CellStyle).Text(invoice.InvoiceNumber ?? "Μ/Δ");
                            table.Cell().Element(CellStyle).Text(invoice.PaymentDate?.ToString("dd/MM/yy") ?? "-");

                            // Payment Method with Reference if available
                            var paymentMethodText = TranslatePaymentMethod(invoice.PaymentMethod);
                            if (!string.IsNullOrWhiteSpace(invoice.PaymentReference))
                            {
                                paymentMethodText += $"\n({invoice.PaymentReference})";
                            }
                            table.Cell().Element(CellStyle).Text(paymentMethodText);

                            table.Cell().Element(CellStyle).AlignRight().Text($"€ {invoice.AllocatedAmount:N2}");
                            rowNum++;
                        }
                    }

                    static IContainer CellStyle(IContainer container)
                    {
                        return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).PaddingVertical(5);
                    }
                });

                _logger.LogInformation("Invoice table rendered successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rendering invoice table in PDF");
                column.Item().Text($"Error rendering invoices: {ex.Message}").FontColor(Colors.Red.Medium);
            }

            // Payment History Section - Show detailed payment breakdown for invoices with payments
            var invoicesWithPayments = receiptEntity.ReceiptInvoices
                .Where(ri => ri.Invoice?.Payments != null && ri.Invoice.Payments.Any(p => !p.IsDeleted))
                .ToList();

            if (invoicesWithPayments.Any())
            {
                column.Item().PaddingTop(20).LineHorizontal(1).LineColor(Colors.Grey.Medium);
                column.Item().PaddingTop(15).Text("Ιστορικό Πληρωμών").FontSize(12).SemiBold();

                foreach (var receiptInvoice in invoicesWithPayments)
                {
                    var invoice = receiptInvoice.Invoice;
                    var payments = invoice.Payments.Where(p => !p.IsDeleted).OrderBy(p => p.PaymentDate).ToList();

                    if (payments.Any())
                    {
                        column.Item().PaddingTop(10).Column(invoicePaymentColumn =>
                        {
                            // Invoice header
                            invoicePaymentColumn.Item().Text($"Τιμολόγιο: {invoice.InvoiceNumber}")
                                .FontSize(10).SemiBold().FontColor(Colors.Blue.Darken1);

                            // Payment summary
                            var totalPaid = payments.Sum(p => p.Amount);
                            invoicePaymentColumn.Item().PaddingTop(2).Text(
                                $"Πληρωμένο: €{totalPaid:N2} / €{invoice.Total:N2}")
                                .FontSize(9).SemiBold().FontColor(Colors.Green.Darken1);

                            // Payment breakdown table
                            invoicePaymentColumn.Item().PaddingTop(5).Table(paymentTable =>
                            {
                                paymentTable.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(2); // Date
                                    columns.RelativeColumn(2); // Amount
                                    columns.RelativeColumn(3); // Method
                                    columns.RelativeColumn(2); // Reference
                                });

                                // Header
                                paymentTable.Header(header =>
                                {
                                    header.Cell().Element(CellStyle).Text("Ημερομηνία").FontSize(8).SemiBold();
                                    header.Cell().Element(CellStyle).Text("Ποσό").FontSize(8).SemiBold();
                                    header.Cell().Element(CellStyle).Text("Μέθοδος").FontSize(8).SemiBold();
                                    header.Cell().Element(CellStyle).Text("Αναφορά").FontSize(8).SemiBold();

                                    static IContainer CellStyle(IContainer container)
                                    {
                                        return container.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                            .PaddingVertical(3);
                                    }
                                });

                                // Payment rows
                                foreach (var payment in payments)
                                {
                                    paymentTable.Cell().Element(CellStyle).Text(payment.PaymentDate.ToString("dd/MM/yyyy")).FontSize(8);
                                    paymentTable.Cell().Element(CellStyle).Text($"€{payment.Amount:N2}").FontSize(8);
                                    paymentTable.Cell().Element(CellStyle).Text(TranslatePaymentMethod(payment.PaymentMethod)).FontSize(8);
                                    paymentTable.Cell().Element(CellStyle).Text(payment.PaymentReference ?? "-").FontSize(7);
                                }

                                static IContainer CellStyle(IContainer container)
                                {
                                    return container.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten3)
                                        .PaddingVertical(3);
                                }
                            });
                        });
                    }
                }
            }

            // Total breakdown with discount
            column.Item().PaddingTop(10).AlignRight().Column(totalColumn =>
            {
                if (receipt.DiscountAmount > 0)
                {
                    // Σύνολο Τιμολογίων
                    totalColumn.Item().Row(row =>
                    {
                        row.AutoItem().Width(120).Text("Σύνολο Τιμολογίων").FontSize(11);
                        row.AutoItem().Text($"€ {receipt.TotalAmount:N2}").FontSize(11);
                    });
                    // Έκπτωση
                    totalColumn.Item().Row(row =>
                    {
                        row.AutoItem().Width(120).Text("Έκπτωση").FontSize(11).FontColor(Colors.Red.Medium);
                        row.AutoItem().Text($"-€ {receipt.DiscountAmount:N2}").FontSize(11).FontColor(Colors.Red.Medium);
                    });
                    // Ποσό Πληρωμής
                    totalColumn.Item().PaddingTop(5).Row(row =>
                    {
                        row.AutoItem().Width(120).Text("Ποσό Πληρωμής").FontSize(12).SemiBold();
                        row.AutoItem().Text($"€ {(receipt.TotalAmount - receipt.DiscountAmount):N2}").FontSize(12).SemiBold();
                    });
                }
                else
                {
                    // No discount - show simple total
                    totalColumn.Item().Row(row =>
                    {
                        row.AutoItem().Width(120).Text("Κατανεμημένο Σύνολο").FontSize(11).SemiBold();
                        row.AutoItem().Text($"€ {receipt.TotalAmount:N2}").FontSize(11).SemiBold();
                    });
                }
            });
        });
    }

    private string TranslatePaymentMethod(string? method)
    {
        if (string.IsNullOrEmpty(method)) return "Μ/Δ";

        return method switch
        {
            "Bank Transfer" => "Τραπεζική Μεταφορά",
            "Cash" => "Μετρητά",
            "Cheque" => "Επιταγή",
            "Credit Card" => "Πιστωτική Κάρτα",
            "Other" => "Άλλο",
            _ => method // Return as-is if not found (in case it's already in Greek)
        };
    }

    public async Task<byte[]> GenerateStatementPdfAsync(int statementId)
    {
        try
        {
            var statement = await _context.Statements
                .FirstOrDefaultAsync(s => s.Id == statementId && !s.IsDeleted);

            if (statement == null)
            {
                throw new InvalidOperationException($"Statement with ID {statementId} not found");
            }

            var allInvoices = await _context.Invoices
                .Include(i => i.Customer)
                .Where(i => !i.IsDeleted &&
                           i.Status != InvoiceStatus.Draft &&
                           i.CreatedDate >= statement.StartDate &&
                           i.CreatedDate <= statement.EndDate)
                .OrderBy(i => i.CreatedDate)
                .ToListAsync();

            var activeInvoices = allInvoices.Where(i => i.Status != InvoiceStatus.Cancelled).ToList();
            var cancelledInvoices = allInvoices.Where(i => i.Status == InvoiceStatus.Cancelled).ToList();

            var pdfBytes = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                    page.Header().Element(ComposeStatementHeader);
                    page.Content().Element(container => ComposeStatementContent(container, statement, activeInvoices, cancelledInvoices));
                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Σελίδα ");
                        x.CurrentPageNumber();
                        x.Span(" από ");
                        x.TotalPages();
                        x.Span(" • ");
                        x.Span(DateTime.UtcNow.ToString("dd/MM/yy HH:mm"));
                    });
                });
            }).GeneratePdf();

            return pdfBytes;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating statement PDF for statement ID: {StatementId}", statementId);
            throw;
        }
    }

    private void ComposeStatementHeader(IContainer container)
    {
        container.Row(row =>
        {
            row.RelativeItem().Column(column =>
            {
                column.Item().Height(60).Image("wwwroot/images/company_logo.jpeg");
                column.Item().PaddingTop(5).Text("A. SAVVA SERVICES COMPANY LTD").FontSize(8).SemiBold();
                column.Item().PaddingTop(5).Text("Ανδρέα Παναγίδη, 5").FontSize(8);
                column.Item().Text("Αραδίππου, 7103, Λάρνακα, Κύπρος").FontSize(8);
                column.Item().Text("Phone: +357 99576190").FontSize(8);
                column.Item().Text("Email: antreasforklift@gmail.com").FontSize(8);
                column.Item().Text("VAT: CY60172438U").FontSize(8);
            });
        });
    }

    private void ComposeStatementContent(IContainer container, Statement statement, List<Invoice> activeInvoices, List<Invoice> cancelledInvoices)
    {
        container.PaddingVertical(20).Column(column =>
        {
            column.Spacing(15);

            column.Item().AlignCenter().Text("Κατάσταση Λογιστηρίου").FontSize(24).SemiBold();
            column.Item().AlignCenter().Text($"Accounting Statement").FontSize(14).Light();

            column.Item().Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().Row(r =>
                    {
                        r.AutoItem().Width(100).Text("Αριθμός:").SemiBold();
                        r.AutoItem().Text(statement.StatementNumber);
                    });
                    col.Item().Row(r =>
                    {
                        r.AutoItem().Width(100).Text("Ημερομηνία:").SemiBold();
                        r.AutoItem().Text(statement.CreatedDate.ToString("dd/MM/yy"));
                    });
                });

                row.RelativeItem().AlignRight().Column(col =>
                {
                    col.Item().Row(r =>
                    {
                        r.AutoItem().Width(80).Text("Περίοδος:").SemiBold();
                        r.AutoItem().Text($"{statement.StartDate:dd/MM/yy} - {statement.EndDate:dd/MM/yy}");
                    });
                });
            });

            column.Item().PaddingTop(10).LineHorizontal(1).LineColor(Colors.Grey.Medium);

            if (activeInvoices.Any())
            {
                column.Item().PaddingTop(15).Text("Τιμολόγια (Active Invoices)").FontSize(12).SemiBold();

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(80);
                        columns.ConstantColumn(70);
                        columns.RelativeColumn(2);
                        columns.ConstantColumn(70);
                        columns.ConstantColumn(70);
                        columns.ConstantColumn(80);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderCellStyle).Text("Αρ. Τιμολογίου").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderCellStyle).Text("Ημερομηνία").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderCellStyle).Text("Πελάτης").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderCellStyle).AlignRight().Text("Ποσό (συμπ. ΦΠΑ)").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderCellStyle).AlignRight().Text("ΦΠΑ").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderCellStyle).Text("Κατάσταση").FontSize(8).SemiBold();

                        static IContainer HeaderCellStyle(IContainer container)
                        {
                            return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten1).PaddingVertical(5).PaddingHorizontal(2);
                        }
                    });

                    foreach (var invoice in activeInvoices)
                    {
                        table.Cell().Element(BodyCellStyle).Text(invoice.InvoiceNumber).FontSize(8);
                        table.Cell().Element(BodyCellStyle).Text(invoice.CreatedDate.ToString("dd/MM/yy")).FontSize(8);
                        table.Cell().Element(BodyCellStyle).Text(invoice.Customer.Name).FontSize(8);
                        table.Cell().Element(BodyCellStyle).AlignRight().Text($"€{invoice.Total:N2}").FontSize(8);
                        table.Cell().Element(BodyCellStyle).AlignRight().Text($"€{invoice.VatAmount:N2}").FontSize(8);
                        table.Cell().Element(BodyCellStyle).Text(TranslateInvoiceStatus(invoice.Status)).FontSize(7);

                        static IContainer BodyCellStyle(IContainer container)
                        {
                            return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).PaddingVertical(3).PaddingHorizontal(2);
                        }
                    }
                });

                column.Item().PaddingTop(10).AlignRight().Column(summaryColumn =>
                {
                    summaryColumn.Item().Row(row =>
                    {
                        row.AutoItem().Width(120).Text("Σύνολο Ενεργών:").SemiBold();
                        row.AutoItem().Text($"€{statement.TotalAmount:N2} (συμπ. ΦΠΑ)").SemiBold();
                    });
                    summaryColumn.Item().Row(row =>
                    {
                        row.AutoItem().Width(120).Text("Σύνολο ΦΠΑ:").SemiBold();
                        row.AutoItem().Text($"€{statement.TotalVatAmount:N2}").SemiBold();
                    });
                });
            }

            if (cancelledInvoices.Any())
            {
                column.Item().PaddingTop(20).Text("Ακυρωμένα Τιμολόγια (Cancelled Invoices)").FontSize(12).SemiBold();

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(80);
                        columns.ConstantColumn(70);
                        columns.RelativeColumn(2);
                        columns.ConstantColumn(70);
                        columns.ConstantColumn(70);
                        columns.ConstantColumn(80);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderCellStyle).Text("Αρ. Τιμολογίου").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderCellStyle).Text("Ημερομηνία").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderCellStyle).Text("Πελάτης").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderCellStyle).AlignRight().Text("Ποσό (συμπ. ΦΠΑ)").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderCellStyle).AlignRight().Text("ΦΠΑ").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderCellStyle).Text("Κατάσταση").FontSize(8).SemiBold();

                        static IContainer HeaderCellStyle(IContainer container)
                        {
                            return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten1).PaddingVertical(5).PaddingHorizontal(2);
                        }
                    });

                    foreach (var invoice in cancelledInvoices)
                    {
                        table.Cell().Element(BodyCellStyle).Text(invoice.InvoiceNumber).FontSize(8);
                        table.Cell().Element(BodyCellStyle).Text(invoice.CreatedDate.ToString("dd/MM/yy")).FontSize(8);
                        table.Cell().Element(BodyCellStyle).Text(invoice.Customer.Name).FontSize(8);
                        table.Cell().Element(BodyCellStyle).AlignRight().Text($"€{invoice.Total:N2}").FontSize(8);
                        table.Cell().Element(BodyCellStyle).AlignRight().Text($"€{invoice.VatAmount:N2}").FontSize(8);
                        table.Cell().Element(BodyCellStyle).Text(TranslateInvoiceStatus(invoice.Status)).FontSize(7);

                        static IContainer BodyCellStyle(IContainer container)
                        {
                            return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).PaddingVertical(3).PaddingHorizontal(2);
                        }
                    }
                });

                column.Item().PaddingTop(10).AlignRight().Column(summaryColumn =>
                {
                    summaryColumn.Item().Row(row =>
                    {
                        row.AutoItem().Width(140).Text("Σύνολο Ακυρωμένων:").SemiBold();
                        row.AutoItem().Text($"€{statement.CancelledAmount:N2} (συμπ. ΦΠΑ)").SemiBold();
                    });
                    summaryColumn.Item().Row(row =>
                    {
                        row.AutoItem().Width(140).Text("Σύνολο ΦΠΑ Ακυρωμένων:").SemiBold();
                        row.AutoItem().Text($"€{statement.CancelledVatAmount:N2}").SemiBold();
                    });
                });
            }

            column.Item().PaddingTop(20).LineHorizontal(2).LineColor(Colors.Grey.Medium);

            column.Item().PaddingTop(10).AlignRight().Column(grandTotalColumn =>
            {
                grandTotalColumn.Item().Row(row =>
                {
                    row.AutoItem().Width(140).Text("ΓΕΝΙΚΟ ΣΥΝΟΛΟ:").FontSize(14).SemiBold();
                    row.AutoItem().Text($"€{statement.TotalAmount:N2} (συμπ. ΦΠΑ)").FontSize(14).SemiBold();
                });
            });

            column.Item().PaddingTop(20).Text($"Σύνολο Τιμολογίων: {statement.InvoiceCount}").FontSize(9);
            if (statement.CancelledInvoiceCount > 0)
            {
                column.Item().Text($"Σύνολο Ακυρωμένων: {statement.CancelledInvoiceCount}").FontSize(9);
            }
        });
    }

    public async Task<byte[]> GenerateCustomerStatementPdfAsync(int customerStatementId)
    {
        try
        {
            var statement = await _context.CustomerStatements
                .Include(s => s.Customer)
                    .ThenInclude(c => c.Emails)
                .FirstOrDefaultAsync(s => s.Id == customerStatementId && !s.IsDeleted);

            if (statement == null)
                throw new InvalidOperationException($"Customer statement with ID {customerStatementId} not found");

            var allInvoices = await _context.Invoices
                .Include(i => i.Payments)
                .Where(i => !i.IsDeleted &&
                            i.CustomerId == statement.CustomerId &&
                            i.Status != InvoiceStatus.Draft &&
                            i.CreatedDate >= statement.StartDate &&
                            i.CreatedDate <= statement.EndDate)
                .OrderBy(i => i.CreatedDate)
                .ToListAsync();

            var invoiceIds = allInvoices.Select(i => i.Id).ToList();
            var jobAddressMap = await _context.Jobs
                .IgnoreQueryFilters()
                .Where(j => j.InvoiceId.HasValue && invoiceIds.Contains(j.InvoiceId.Value))
                .Select(j => new { j.InvoiceId, j.Address })
                .ToListAsync();
            var addressByInvoiceId = jobAddressMap
                .GroupBy(j => j.InvoiceId!.Value)
                .ToDictionary(g => g.Key, g => g.First().Address);

            var activeInvoices = allInvoices.Where(i => i.Status != InvoiceStatus.Cancelled).ToList();
            var cancelledInvoices = allInvoices.Where(i => i.Status == InvoiceStatus.Cancelled).ToList();

            var pdfBytes = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                    page.Header().Element(ComposeStatementHeader);
                    page.Content().Element(c => ComposeCustomerStatementContent(c, statement, activeInvoices, cancelledInvoices, addressByInvoiceId));
                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Σελίδα ");
                        x.CurrentPageNumber();
                        x.Span(" από ");
                        x.TotalPages();
                        x.Span(" • ");
                        x.Span(DateTime.UtcNow.ToString("dd/MM/yy HH:mm"));
                    });
                });
            }).GeneratePdf();

            return pdfBytes;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating customer statement PDF for ID: {Id}", customerStatementId);
            throw;
        }
    }

    private void ComposeCustomerStatementContent(IContainer container, CustomerStatement statement, List<Invoice> activeInvoices, List<Invoice> cancelledInvoices, Dictionary<int, string> addressByInvoiceId)
    {
        container.PaddingVertical(20).Column(column =>
        {
            column.Spacing(15);

            // Title
            column.Item().AlignCenter().Text("Κατάσταση Πελάτη").FontSize(22).SemiBold();
            column.Item().AlignCenter().Text("Customer Statement").FontSize(13).Light();

            // Statement info + Customer info
            column.Item().Row(row =>
            {
                // Customer details (left)
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text(statement.Customer.Name).FontSize(11).SemiBold();
                    if (!string.IsNullOrEmpty(statement.Customer.Phone))
                        col.Item().Text($"Τηλ: {statement.Customer.Phone}").FontSize(9);
                    foreach (var email in statement.Customer.Emails)
                        col.Item().Text(email.Email).FontSize(9);
                    if (!string.IsNullOrEmpty(statement.Customer.VatNumber))
                        col.Item().Text($"ΑΦΜ: {statement.Customer.VatNumber}").FontSize(9);
                    if (!string.IsNullOrEmpty(statement.Customer.CompanyRegistrationNumber))
                        col.Item().Text($"Αρ. Εταιρείας: {statement.Customer.CompanyRegistrationNumber}").FontSize(9);
                });

                // Statement details (right)
                row.RelativeItem().AlignRight().Column(col =>
                {
                    col.Item().Row(r =>
                    {
                        r.AutoItem().Width(80).Text("Αριθμός:").SemiBold().FontSize(9);
                        r.AutoItem().Text(statement.StatementNumber).FontSize(9);
                    });
                    col.Item().Row(r =>
                    {
                        r.AutoItem().Width(80).Text("Ημερομηνία:").SemiBold().FontSize(9);
                        r.AutoItem().Text(statement.CreatedDate.ToString("dd/MM/yyyy")).FontSize(9);
                    });
                    col.Item().Row(r =>
                    {
                        r.AutoItem().Width(80).Text("Περίοδος:").SemiBold().FontSize(9);
                        r.AutoItem().Text($"{statement.StartDate:dd/MM/yyyy} - {statement.EndDate:dd/MM/yyyy}").FontSize(9);
                    });
                });
            });

            column.Item().LineHorizontal(1).LineColor(Colors.Grey.Medium);

            // Active invoices table
            if (activeInvoices.Any())
            {
                column.Item().PaddingTop(5).Text("Τιμολόγια").FontSize(11).SemiBold();

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(70);  // Invoice #
                        columns.ConstantColumn(60);  // Date
                        columns.ConstantColumn(70);  // Status
                        columns.RelativeColumn(2);   // Payment Method
                        columns.RelativeColumn();    // Amount (excl VAT)
                        columns.RelativeColumn();    // VAT
                        columns.RelativeColumn();    // Total
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderStyle).Text("Αρ. Τιμολ.").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderStyle).Text("Ημερομηνία").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderStyle).Text("Κατάσταση").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderStyle).Text("Τρόπος Πληρ.").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderStyle).AlignRight().Text("Ποσό").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderStyle).AlignRight().Text("ΦΠΑ").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderStyle).AlignRight().Text("Σύνολο").FontSize(8).SemiBold();

                        static IContainer HeaderStyle(IContainer c) =>
                            c.BorderBottom(1).BorderColor(Colors.Grey.Lighten1).PaddingVertical(4).PaddingHorizontal(2);
                    });

                    foreach (var invoice in activeInvoices)
                    {
                        var activePayments = invoice.Payments.Where(p => !p.IsDeleted).OrderBy(p => p.PaymentDate).ToList();
                        var isPartiallyPaid = invoice.Status == InvoiceStatus.PartiallyPaid;
                        var amountRemaining = isPartiallyPaid ? invoice.Total - activePayments.Sum(p => p.Amount) : (decimal?)null;

                        addressByInvoiceId.TryGetValue(invoice.Id, out var jobAddress);

                        table.Cell().Element(BodyStyle).Column(c =>
                        {
                            c.Item().Text(invoice.InvoiceNumber).FontSize(8);
                            if (!string.IsNullOrEmpty(jobAddress))
                                c.Item().Text(jobAddress).FontSize(6.5f).FontColor(Colors.Grey.Darken1);
                        });
                        table.Cell().Element(BodyStyle).Text(invoice.CreatedDate.ToString("dd/MM/yy")).FontSize(8);
                        table.Cell().Element(BodyStyle).Text(TranslateInvoiceStatus(invoice.Status)).FontSize(7);
                        table.Cell().Element(BodyStyle).Column(c =>
                        {
                            if (activePayments.Any())
                            {
                                foreach (var payment in activePayments)
                                {
                                    var paymentColor = isPartiallyPaid ? Colors.Orange.Darken1 : Colors.Green.Darken1;
                                    var lineText = $"€{payment.Amount:N2} {TranslatePaymentMethod(payment.PaymentMethod)}";
                                    if (!string.IsNullOrEmpty(payment.PaymentReference))
                                        lineText += $" ({payment.PaymentReference})";
                                    c.Item().Text(lineText).FontSize(7).FontColor(paymentColor);
                                }
                            }
                            else
                            {
                                var paymentText = TranslatePaymentMethod(invoice.PaymentMethod);
                                if (!string.IsNullOrEmpty(invoice.PaymentReference))
                                    paymentText += $" ({invoice.PaymentReference})";
                                c.Item().Text(paymentText).FontSize(7);
                            }
                        });
                        table.Cell().Element(BodyStyle).AlignRight().Text($"€{invoice.Subtotal:N2}").FontSize(8);
                        table.Cell().Element(BodyStyle).AlignRight().Text($"€{invoice.VatAmount:N2}").FontSize(8);
                        table.Cell().Element(BodyStyle).AlignRight().Column(c =>
                        {
                            c.Item().AlignRight().Text($"€{invoice.Total:N2}").FontSize(8);
                            if (amountRemaining.HasValue)
                                c.Item().AlignRight().Text($"Υπόλοιπο: €{amountRemaining:N2}").FontSize(7).FontColor(Colors.Orange.Darken1);
                        });

                        static IContainer BodyStyle(IContainer c) =>
                            c.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).PaddingVertical(3).PaddingHorizontal(2);
                    }
                });
            }

            // Cancelled invoices table
            if (cancelledInvoices.Any())
            {
                column.Item().PaddingTop(15).Text("Ακυρωμένα Τιμολόγια").FontSize(11).SemiBold().FontColor(Colors.Grey.Darken1);

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(70);
                        columns.ConstantColumn(60);
                        columns.ConstantColumn(70);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderStyle).Text("Αρ. Τιμολ.").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderStyle).Text("Ημερομηνία").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderStyle).Text("Κατάσταση").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderStyle).Text("Τρόπος Πληρ.").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderStyle).AlignRight().Text("Ποσό").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderStyle).AlignRight().Text("ΦΠΑ").FontSize(8).SemiBold();
                        header.Cell().Element(HeaderStyle).AlignRight().Text("Σύνολο").FontSize(8).SemiBold();

                        static IContainer HeaderStyle(IContainer c) =>
                            c.BorderBottom(1).BorderColor(Colors.Grey.Lighten1).PaddingVertical(4).PaddingHorizontal(2);
                    });

                    foreach (var invoice in cancelledInvoices)
                    {
                        addressByInvoiceId.TryGetValue(invoice.Id, out var jobAddress);

                        table.Cell().Element(BodyStyle).Column(c =>
                        {
                            c.Item().Text(invoice.InvoiceNumber).FontSize(8).FontColor(Colors.Grey.Medium);
                            if (!string.IsNullOrEmpty(jobAddress))
                                c.Item().Text(jobAddress).FontSize(6.5f).FontColor(Colors.Grey.Lighten1);
                        });
                        table.Cell().Element(BodyStyle).Text(invoice.CreatedDate.ToString("dd/MM/yy")).FontSize(8).FontColor(Colors.Grey.Medium);
                        table.Cell().Element(BodyStyle).Text(TranslateInvoiceStatus(invoice.Status)).FontSize(7).FontColor(Colors.Grey.Medium);
                        table.Cell().Element(BodyStyle).Text(TranslatePaymentMethod(invoice.PaymentMethod)).FontSize(7).FontColor(Colors.Grey.Medium);
                        table.Cell().Element(BodyStyle).AlignRight().Text($"€{invoice.Subtotal:N2}").FontSize(8).FontColor(Colors.Grey.Medium);
                        table.Cell().Element(BodyStyle).AlignRight().Text($"€{invoice.VatAmount:N2}").FontSize(8).FontColor(Colors.Grey.Medium);
                        table.Cell().Element(BodyStyle).AlignRight().Text($"€{invoice.Total:N2}").FontSize(8).FontColor(Colors.Grey.Medium);

                        static IContainer BodyStyle(IContainer c) =>
                            c.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).PaddingVertical(3).PaddingHorizontal(2);
                    }
                });
            }

            // Totals summary
            column.Item().PaddingTop(20).LineHorizontal(2).LineColor(Colors.Grey.Medium);

            column.Item().PaddingTop(10).AlignRight().Column(totals =>
            {
                totals.Item().Row(r =>
                {
                    r.AutoItem().Width(160).Text("Σύνολο Τιμολογίων:").FontSize(9);
                    r.AutoItem().Text($"€{statement.TotalInvoiced:N2}").FontSize(9);
                });
                if (statement.TotalPaid > 0)
                {
                    totals.Item().Row(r =>
                    {
                        r.AutoItem().Width(160).Text("Πληρωμένα:").FontSize(9).FontColor(Colors.Green.Darken1);
                        r.AutoItem().Text($"€{statement.TotalPaid:N2}").FontSize(9).FontColor(Colors.Green.Darken1);
                    });
                }
                if (statement.TotalPartiallyPaid > 0)
                {
                    totals.Item().Row(r =>
                    {
                        r.AutoItem().Width(160).Text("Μερικώς Πληρωμένα:").FontSize(9).FontColor(Colors.Orange.Darken1);
                        r.AutoItem().Text($"€{statement.TotalPartiallyPaid:N2}").FontSize(9).FontColor(Colors.Orange.Darken1);
                    });
                }
                if (statement.TotalCancelled > 0)
                {
                    totals.Item().Row(r =>
                    {
                        r.AutoItem().Width(160).Text("Ακυρωμένα:").FontSize(9).FontColor(Colors.Grey.Medium);
                        r.AutoItem().Text($"€{statement.TotalCancelled:N2}").FontSize(9).FontColor(Colors.Grey.Medium);
                    });
                }
                totals.Item().PaddingTop(5).Row(r =>
                {
                    r.AutoItem().Width(160).Text("Υπόλοιπο:").FontSize(13).SemiBold().FontColor(Colors.Red.Darken1);
                    r.AutoItem().Text($"€{statement.OutstandingBalance:N2}").FontSize(13).SemiBold().FontColor(Colors.Red.Darken1);
                });
            });
        });
    }

    private string TranslateInvoiceStatus(InvoiceStatus status)
    {
        return status switch
        {
            InvoiceStatus.Draft => "Πρόχειρο",
            InvoiceStatus.Sent => "Απεσταλμένο",
            InvoiceStatus.Delivered => "Παραδοθέν",
            InvoiceStatus.PartiallyPaid => "Μερικώς Πληρωμένο",
            InvoiceStatus.Paid => "Πληρωμένο",
            InvoiceStatus.Overdue => "Ληξιπρόθεσμο",
            InvoiceStatus.Cancelled => "Ακυρωμένο",
            _ => status.ToString()
        };
    }

    public async Task<byte[]> GeneratePayslipPdfAsync(int payslipId)
    {
        try
        {
            var payslip = await _context.Payslips
                .Include(p => p.Employee)
                .Include(p => p.PayrollRun)
                .FirstOrDefaultAsync(p => p.Id == payslipId && !p.IsDeleted);

            if (payslip == null)
                throw new InvalidOperationException($"Payslip with ID {payslipId} not found");

            // A draft is still editable, so a PDF of one would look final while its figures can
            // still change. Guarding here rather than only in the UI covers the send path too,
            // which generates the PDF through this method.
            if (payslip.Status == PayslipStatus.Draft)
                throw new InvalidOperationException(
                    "Η μισθοδοσία είναι πρόχειρη. Εκδώστε την πρώτα για να κατεβάσετε το PDF.");

            var pdfBytes = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                    page.Header().Element(ComposePayslipHeader);
                    page.Content().Element(c => ComposePayslipContent(c, payslip));
                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Σελίδα ");
                        x.CurrentPageNumber();
                        x.Span(" από ");
                        x.TotalPages();
                        x.Span(" • ");
                        x.Span(DateTime.UtcNow.ToString("dd/MM/yy HH:mm"));
                    });
                });
            }).GeneratePdf();

            return pdfBytes;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating payslip PDF for ID: {PayslipId}", payslipId);
            throw;
        }
    }

    /// <summary>
    /// Same company block as the other documents, with the Α.Μ.Ε. employer registration number
    /// that the payroll statement needs and the invoices do not.
    /// </summary>
    private void ComposePayslipHeader(IContainer container)
    {
        container.Row(row =>
        {
            row.RelativeItem().Column(column =>
            {
                column.Item().Height(60).Image("wwwroot/images/company_logo.jpeg");
                column.Item().PaddingTop(5).Text("A. SAVVA SERVICES COMPANY LTD").FontSize(8).SemiBold();
                column.Item().Text("Α.Μ.Ε. 3584987/4/5224").FontSize(8);
                column.Item().PaddingTop(5).Text("Ανδρέα Παναγίδη, 5").FontSize(8);
                column.Item().Text("Αραδίππου, 7103, Λάρνακα, Κύπρος").FontSize(8);
                column.Item().Text("Phone: +357 99576190").FontSize(8);
                column.Item().Text("Email: antreasforklift@gmail.com").FontSize(8);
                column.Item().Text("VAT: CY60172438U").FontSize(8);
            });
        });
    }

    /// <summary>
    /// Reproduces the client's own payslip layout: three labelled sections side by side
    /// (Απολαβές / Εργοδοτικές Εισφορές / Αποκοπές υπαλλήλων), their totals row, then the net
    /// block and a signature footer.
    /// </summary>
    private void ComposePayslipContent(IContainer container, Payslip payslip)
    {
        var monthName = GreekMonths.Name(payslip.Month).ToUpperInvariant();

        container.PaddingVertical(20).Column(column =>
        {
            column.Spacing(12);

            column.Item().AlignCenter().Text("ΚΑΤΑΣΤΑΣΗ ΜΙΣΘΟΔΟΣΙΑΣ").FontSize(18).SemiBold();
            column.Item().AlignCenter().Text($"ΓΙΑ ΤΟΝ ΜΗΝΑ: {monthName} {payslip.Year}").FontSize(12);

            if (payslip.Status == PayslipStatus.Cancelled)
            {
                column.Item().AlignCenter().Text("ΑΚΥΡΩΜΕΝΗ")
                    .FontSize(14).SemiBold().FontColor(Colors.Red.Darken1);
            }

            // Employee block
            column.Item().PaddingTop(5).Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text(payslip.Employee.FullName).FontSize(11).SemiBold();
                    col.Item().Text($"Α.Δ.Τ. {payslip.Employee.IdCardNumber}").FontSize(9);
                    col.Item().Text($"Α.Κ.Α. {payslip.Employee.SocialInsuranceNumber}").FontSize(9);
                });

                row.AutoItem().Column(col =>
                {
                    col.Item().AlignRight().Text($"Αρ. {payslip.PayslipNumber}").FontSize(9);
                    col.Item().AlignRight().Text(payslip.CreatedDate.ToString("dd/MM/yyyy")).FontSize(9);
                });
            });

            column.Item().LineHorizontal(1).LineColor(Colors.Grey.Medium);

            // The three sections, as label/value pairs side by side.
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2.2f);   // Απολαβές label
                    columns.RelativeColumn(1.1f);   // Απολαβές value
                    columns.RelativeColumn(2.6f);   // Εργοδοτικές Εισφορές label
                    columns.RelativeColumn(1.1f);   // Εργοδοτικές Εισφορές value
                    columns.RelativeColumn(2.4f);   // Αποκοπές label
                    columns.RelativeColumn(1.1f);   // Αποκοπές value
                });

                table.Header(header =>
                {
                    header.Cell().ColumnSpan(2).Element(SectionStyle).Text("Απολαβές").FontSize(9).SemiBold();
                    header.Cell().ColumnSpan(2).Element(SectionStyle).Text("Εργοδοτικές Εισφορές").FontSize(9).SemiBold();
                    header.Cell().ColumnSpan(2).Element(SectionStyle).Text("Αποκοπές υπαλλήλων").FontSize(9).SemiBold();

                    static IContainer SectionStyle(IContainer c) =>
                        c.Background(Colors.Grey.Lighten3)
                         .BorderBottom(1).BorderColor(Colors.Grey.Medium)
                         .PaddingVertical(4).PaddingHorizontal(3);
                });

                // Row 1
                AddCell(table, "Βασικός Μισθός");
                AddAmount(table, payslip.BasicSalary);
                AddCell(table, "Ταμείο Αδειών");
                AddAmount(table, payslip.HolidayFund);
                AddCell(table, "Ταμείο Κοιν.Ασφαλίσεων");
                AddAmount(table, payslip.SocialInsuranceEmployee);

                // Row 2. Absence days and income tax are deliberately left blank: the client does
                // not use them, and no formula for either was ever supplied.
                AddCell(table, "Μέρες απουσίας");
                AddCell(table, payslip.DaysAbsent > 0 ? payslip.DaysAbsent.ToString() : string.Empty, alignRight: true);
                AddCell(table, "Ταμείο Κοιν.Ασφαλίσεων");
                AddAmount(table, payslip.SocialInsuranceEmployer);
                AddCell(table, "Φόρος Εισοδήματος");
                AddCell(table, string.Empty, alignRight: true);

                // Row 3
                AddCell(table, string.Empty);
                AddCell(table, string.Empty);
                AddCell(table, "Σχέδιο Υγείας");
                AddAmount(table, payslip.GhsEmployer);
                AddCell(table, "Σχέδιο Υγείας");
                AddAmount(table, payslip.GhsEmployee);

                // Row 4
                AddCell(table, string.Empty);
                AddCell(table, string.Empty);
                AddCell(table, "Ταμείο Κοινωνικής Συνοχής");
                AddAmount(table, payslip.SocialCohesion);
                AddCell(table, string.Empty);
                AddCell(table, string.Empty);

                // Row 5
                AddCell(table, string.Empty);
                AddCell(table, string.Empty);
                AddCell(table, "Ταμείο Πλεονάζοντος Προσωπικού");
                AddAmount(table, payslip.Redundancy);
                AddCell(table, string.Empty);
                AddCell(table, string.Empty);

                // Row 6
                AddCell(table, string.Empty);
                AddCell(table, string.Empty);
                AddCell(table, "Ταμείο Βιομηχανικής Κατάρτισης");
                AddAmount(table, payslip.IndustrialTraining);
                AddCell(table, string.Empty);
                AddCell(table, string.Empty);

                // Totals
                AddTotalLabel(table, "ΣΥΝΟΛΟ ΑΠΟΛΑΒΩΝ");
                AddTotalAmount(table, payslip.BasicSalary);
                AddTotalLabel(table, "ΣΥΝΟΛΟ ΕΙΣΦΟΡΩΝ");
                AddTotalAmount(table, payslip.TotalEmployerContributions);
                AddTotalLabel(table, "ΣΥΝΟΛΟ ΑΠΟΚΟΠΩΝ");
                AddTotalAmount(table, payslip.TotalEmployeeDeductions);
            });

            // Net block
            column.Item().PaddingTop(10).AlignRight().Column(totals =>
            {
                totals.Item().Row(r =>
                {
                    r.AutoItem().Width(170).Text("ΚΑΘΑΡΕΣ ΑΠΟΛΑΒΕΣ:").FontSize(10).SemiBold();
                    r.AutoItem().Width(90).AlignRight().Text($"€{payslip.NetPay:N2}").FontSize(10).SemiBold();
                });

                totals.Item().Row(r =>
                {
                    r.AutoItem().Width(170).Text("ΟΔΟΙΠΟΡΙΚΑ:").FontSize(10);
                    r.AutoItem().Width(90).AlignRight()
                        .Text(payslip.TravelAllowance > 0 ? $"€{payslip.TravelAllowance:N2}" : string.Empty).FontSize(10);
                });

                totals.Item().PaddingTop(4).Row(r =>
                {
                    r.AutoItem().Width(170).Text("ΟΛΙΚΟ ΠΛΗΡΩΤΕΟ ΠΟΣΟ:")
                        .FontSize(12).SemiBold().FontColor(Colors.Green.Darken2);
                    r.AutoItem().Width(90).AlignRight().Text($"€{payslip.TotalPayable:N2}")
                        .FontSize(12).SemiBold().FontColor(Colors.Green.Darken2);
                });
            });

            if (payslip.Status == PayslipStatus.Cancelled && !string.IsNullOrWhiteSpace(payslip.CancellationReason))
            {
                column.Item().PaddingTop(10).Text($"Λόγος ακύρωσης: {payslip.CancellationReason}")
                    .FontSize(9).FontColor(Colors.Red.Darken1);
            }

            // Signature footer, matching the client's own payslip.
            column.Item().PaddingTop(35).Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().LineHorizontal(1).LineColor(Colors.Grey.Darken1);
                    col.Item().PaddingTop(3).Text("ΗΜΕΡΟΜΗΝΙΑ").FontSize(8);
                });

                row.ConstantItem(40);

                row.RelativeItem().Column(col =>
                {
                    col.Item().LineHorizontal(1).LineColor(Colors.Grey.Darken1);
                    col.Item().PaddingTop(3).Text("ΥΠΟΓΡΑΦΗ ΥΠΑΛΛΗΛΟΥ").FontSize(8);
                });
            });
        });

        static void AddCell(TableDescriptor table, string text, bool alignRight = false)
        {
            var cell = table.Cell().Element(BodyStyle);
            if (alignRight) cell = cell.AlignRight();
            cell.Text(text).FontSize(8);
        }

        static void AddAmount(TableDescriptor table, decimal amount)
        {
            table.Cell().Element(BodyStyle).AlignRight()
                .Text(amount > 0 ? $"{amount:N2}" : string.Empty).FontSize(8);
        }

        static void AddTotalLabel(TableDescriptor table, string text) =>
            table.Cell().Element(TotalStyle).Text(text).FontSize(8).SemiBold();

        static void AddTotalAmount(TableDescriptor table, decimal amount) =>
            table.Cell().Element(TotalStyle).AlignRight().Text($"{amount:N2}").FontSize(8).SemiBold();

        static IContainer BodyStyle(IContainer c) =>
            c.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).PaddingVertical(3).PaddingHorizontal(3);

        static IContainer TotalStyle(IContainer c) =>
            c.BorderTop(1).BorderColor(Colors.Grey.Medium)
             .Background(Colors.Grey.Lighten4)
             .PaddingVertical(4).PaddingHorizontal(3);
    }
}