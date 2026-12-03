using Invoqs.API.DTOs;
using Invoqs.API.Interfaces;
using Invoqs.API.Models;
using Microsoft.Extensions.Options;
using sib_api_v3_sdk.Api;
using sib_api_v3_sdk.Client;
using sib_api_v3_sdk.Model;

namespace Invoqs.API.Services;

public class EmailService : IEmailService
{
    private readonly EmailSettings _emailSettings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(
        IOptions<EmailSettings> emailSettings,
        ILogger<EmailService> logger)
    {
        _emailSettings = emailSettings.Value;
        _logger = logger;
    }

    public async Task<EmailResponseDto> SendInvoiceEmailAsync(InvoiceDTO invoice, byte[] pdfData, List<string>? recipientEmails = null)
    {
        try
        {
            _logger.LogInformation("Starting to send invoice email for Invoice ID: {InvoiceId}", invoice.Id);

            // Validate invoice
            if (invoice == null)
            {
                _logger.LogWarning("Invoice is null");
                return new EmailResponseDto
                {
                    Success = false,
                    ErrorMessage = "Invoice not found"
                };
            }

            // Determine recipient emails
            var emails = (recipientEmails != null && recipientEmails.Count > 0)
                ? recipientEmails
                : new List<string> { invoice.CustomerEmail ?? "" };

            // Validate we have at least one valid email
            if (emails.All(e => string.IsNullOrWhiteSpace(e)))
            {
                _logger.LogWarning("Customer has no email address for Invoice ID: {InvoiceId}", invoice.Id);
                return new EmailResponseDto
                {
                    Success = false,
                    ErrorMessage = "Customer has no email address"
                };
            }

            // Build email message - first email as TO, rest as BCC
            var emailMessage = new EmailMessageDto
            {
                ToEmail = emails[0],
                ToName = invoice.CustomerName,
                BccEmails = emails.Skip(1).ToList(),
                Subject = $"Τιμολόγιο #{invoice.InvoiceNumber}",
                HtmlBody = GenerateInvoiceEmailHtml(invoice),
                AttachmentData = pdfData,
                AttachmentFileName = $"Invoice_{invoice.InvoiceNumber}.pdf"
            };

            // Send email with retry logic
            return await SendEmailWithRetryAsync(emailMessage, 3);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send invoice email for Invoice ID: {InvoiceId}", invoice?.Id);
            return new EmailResponseDto
            {
                Success = false,
                ErrorMessage = $"Failed to send email: {ex.Message}"
            };
        }
    }

    public async Task<EmailResponseDto> SendReceiptEmailAsync(ReceiptDTO receipt, byte[] pdfData, List<string>? recipientEmails = null)
    {
        try
        {
            _logger.LogInformation("Starting to send receipt email for Receipt ID: {ReceiptId}", receipt.Id);

            // Validate receipt
            if (receipt == null)
            {
                _logger.LogWarning("Receipt is null");
                return new EmailResponseDto
                {
                    Success = false,
                    ErrorMessage = "Receipt not found"
                };
            }

            // Determine recipient emails
            var emails = (recipientEmails != null && recipientEmails.Count > 0)
                ? recipientEmails
                : new List<string> { receipt.CustomerEmail ?? "" };

            // Validate we have at least one valid email
            if (emails.All(e => string.IsNullOrWhiteSpace(e)))
            {
                _logger.LogWarning("Customer has no email address for Receipt ID: {ReceiptId}", receipt.Id);
                return new EmailResponseDto
                {
                    Success = false,
                    ErrorMessage = "Customer has no email address"
                };
            }

            // Build email message - first email as TO, rest as BCC
            var emailMessage = new EmailMessageDto
            {
                ToEmail = emails[0],
                ToName = receipt.CustomerName,
                BccEmails = emails.Skip(1).ToList(),
                Subject = $"Απόδειξη Πληρωμής #{receipt.ReceiptNumber}",
                HtmlBody = GenerateReceiptEmailHtml(receipt),
                AttachmentData = pdfData,
                AttachmentFileName = $"Receipt_{receipt.ReceiptNumber}.pdf"
            };

            // Send email with retry logic
            return await SendEmailWithRetryAsync(emailMessage, 3);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send receipt email for Receipt ID: {ReceiptId}", receipt?.Id);
            return new EmailResponseDto
            {
                Success = false,
                ErrorMessage = $"Failed to send email: {ex.Message}"
            };
        }
    }

    private async Task<EmailResponseDto> SendEmailWithRetryAsync(EmailMessageDto emailMessage, int maxRetries)
    {
        int attempt = 0;
        Exception? lastException = null;

        while (attempt < maxRetries)
        {
            attempt++;
            try
            {
                _logger.LogInformation("Sending email attempt {Attempt} of {MaxRetries} to {Email}",
                    attempt, maxRetries, emailMessage.ToEmail);

                var messageId = SendEmailAsync(emailMessage);

                _logger.LogInformation("Email sent successfully to {Email}, MessageId: {MessageId}",
                    emailMessage.ToEmail, messageId);

                return new EmailResponseDto
                {
                    Success = true,
                    MessageId = messageId
                };
            }
            catch (Exception ex)
            {
                lastException = ex;
                _logger.LogWarning(ex, "Email send attempt {Attempt} failed. Will retry...", attempt);

                if (attempt < maxRetries)
                {
                    // Exponential backoff: 2s, 4s, 8s
                    var delaySeconds = Math.Pow(2, attempt);
                    await System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(delaySeconds));
                }
            }
        }

        _logger.LogError(lastException, "Failed to send email after {MaxRetries} attempts", maxRetries);
        return new EmailResponseDto
        {
            Success = false,
            ErrorMessage = $"Failed after {maxRetries} attempts: {lastException?.Message}"
        };
    }

    private string SendEmailAsync(EmailMessageDto emailMessage)
    {
        try
        {
            // Configure Brevo API
            Configuration.Default.ApiKey.Clear();
            Configuration.Default.ApiKey.Add("api-key", _emailSettings.ApiKey);

            var apiInstance = new TransactionalEmailsApi();

            // Create sender
            var sender = new SendSmtpEmailSender(
                _emailSettings.SenderName,
                _emailSettings.SenderEmail
            );

            // Create recipient
            var to = new List<SendSmtpEmailTo>
        {
            new SendSmtpEmailTo(emailMessage.ToEmail, emailMessage.ToName)
        };

            // Prepare email
            var sendSmtpEmail = new SendSmtpEmail(
                sender: sender,
                to: to,
                subject: emailMessage.Subject,
                htmlContent: emailMessage.HtmlBody
            );

            // Add attachment if provided
            if (emailMessage.AttachmentData != null && !string.IsNullOrWhiteSpace(emailMessage.AttachmentFileName))
            {
                var attachment = new SendSmtpEmailAttachment
                {
                    Content = emailMessage.AttachmentData,
                    Name = emailMessage.AttachmentFileName
                };
                sendSmtpEmail.Attachment = new List<SendSmtpEmailAttachment> { attachment };
            }

            // Add BCC recipients if any
            if (emailMessage.BccEmails.Count > 0)
            {
                sendSmtpEmail.Bcc = emailMessage.BccEmails
                    .Where(email => !string.IsNullOrWhiteSpace(email))
                    .Select(email => new SendSmtpEmailBcc(email))
                    .ToList();
            }

            // Send email
            _logger.LogInformation("Sending email via Brevo API to {Email}", emailMessage.ToEmail);
            var result = apiInstance.SendTransacEmail(sendSmtpEmail);

            _logger.LogInformation("Email sent successfully via Brevo API. MessageId: {MessageId}", result.MessageId);
            return result.MessageId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Brevo API send failed");
            throw;
        }
    }

    private string GenerateInvoiceEmailHtml(InvoiceDTO invoice)
    {
        return $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset='utf-8'>
                <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background-color: #2563eb; color: white; padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }}
                    .content {{ background-color: #f9fafb; padding: 30px; border: 1px solid #e5e7eb; }}
                    .invoice-details {{ background-color: white; padding: 20px; border-radius: 8px; margin: 20px 0; }}
                    .detail-row {{ display: flex; justify-content: space-between; padding: 10px 0; border-bottom: 1px solid #e5e7eb; }}
                    .detail-label {{ font-weight: bold; color: #6b7280; }}
                    .detail-value {{ color: #111827; }}
                    .amount {{ font-size: 24px; font-weight: bold; color: #2563eb; }}
                    .footer {{ background-color: #f3f4f6; padding: 20px; text-align: center; font-size: 12px; color: #6b7280; border-radius: 0 0 8px 8px; }}
                    .button {{ display: inline-block; background-color: #2563eb; color: white; padding: 12px 30px; text-decoration: none; border-radius: 6px; margin: 20px 0; }}
                </style>
            </head>
            <body>
                <div class='header'>
                    <h1>Τιμολόγιο από Invoqs</h1>
                </div>
                <div class='content'>
                    <p>Αγαπητέ/ή {invoice.CustomerName},</p>
                    <p>Σας ευχαριστούμε για την συνεργασία σας. Παρακαλώ βρείτε το τιμολόγιό σας συνημμένο σε αυτό το email.</p>
                    
                    <div class='invoice-details'>
                        <div class='detail-row'>
                            <span class='detail-label'>Αριθμός Τιμολογίου:</span>
                            <span class='detail-value'>{invoice.InvoiceNumber}</span>
                        </div>
                        <div class='detail-row'>
                            <span class='detail-label'>Ημερομηνία Τιμολογίου:</span>
                            <span class='detail-value'>{invoice.CreatedDate:MMMM dd, yyyy}</span>
                        </div>
                        <div class='detail-row'>
                            <span class='detail-label'>Ημερομηνία Λήξης:</span>
                            <span class='detail-value'>{(invoice.DueDate.HasValue ? invoice.DueDate.Value.ToString("MMMM dd, yyyy") : "N/A")}</span>
                        </div>
                        <div class='detail-row'>
                            <span class='detail-label'>Συνολικό Ποσό:</span>
                            <span class='detail-value amount'>€{invoice.Total:N2}</span>
                        </div>
                    </div>
                    
                    <p>Εάν έχετε οποιεσδήποτε ερωτήσεις σχετικά με αυτό το τιμολόγιο, μη διστάσετε να επικοινωνήσετε μαζί μας.</p>
                    <p>Με εκτίμηση,<br>ANDREAS SAVVA SERVICES COMPANY LTD</p>
                </div>
                <div class='footer'>
                    <p>Αυτό είναι ένα αυτοματοποιημένο email. Παρακαλώ μην απαντήσετε απευθείας σε αυτό το μήνυμα.</p>
                    <p>&copy; {DateTime.Now.Year} Invoqs. Με επιφύλαξη παντός δικαιώματος.</p>
                </div>
            </body>
            </html>";
    }

    private string GenerateReceiptEmailHtml(ReceiptDTO receipt)
    {
        return $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset='utf-8'>
                <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background-color: #10b981; color: white; padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }}
                    .content {{ background-color: #f9fafb; padding: 30px; border: 1px solid #e5e7eb; }}
                    .receipt-details {{ background-color: white; padding: 20px; border-radius: 8px; margin: 20px 0; }}
                    .detail-row {{ display: flex; justify-content: space-between; padding: 10px 0; border-bottom: 1px solid #e5e7eb; }}
                    .detail-label {{ font-weight: bold; color: #6b7280; }}
                    .detail-value {{ color: #111827; }}
                    .amount {{ font-size: 24px; font-weight: bold; color: #10b981; }}
                    .footer {{ background-color: #f3f4f6; padding: 20px; text-align: center; font-size: 12px; color: #6b7280; border-radius: 0 0 8px 8px; }}
                    .checkmark {{ font-size: 48px; color: #10b981; }}
                </style>
            </head>
            <body>
                <div class='header'>
                    <div class='checkmark'>✓</div>
                    <h1>Πληρωμή Ληφθείσα</h1>
                </div>
                <div class='content'>
                    <p>Αγαπητέ/ή {receipt.CustomerName},</p>
                    <p>Σας ευχαριστούμε για την πληρωμή σας. Αυτό το email επιβεβαιώνει ότι έχουμε λάβει την πληρωμή σας.</p>

                    <div class='receipt-details'>
                        <div class='detail-row'>
                            <span class='detail-label'>Αριθμός Απόδειξης:</span>
                            <span class='detail-value'>{receipt.ReceiptNumber}</span>
                        </div>
                        <div class='detail-row'>
                            <span class='detail-label'>Ποσό που Πληρώθηκε:</span>
                            <span class='detail-value amount'>€{receipt.TotalAmount:N2}</span>
                        </div>
                    </div>

                    <p>Η απόδειξη πληρωμής σας είναι συνημμένη σε αυτό το email για τα αρχεία σας.</p>
                    <p>Σας ευχαριστούμε για την συνεργασία σας!</p>
                    <p>Με εκτίμηση,<br>ANDREAS SAVVA SERVICES COMPANY LTD</p>
                </div>
                <div class='footer'>
                    <p>This is an automated email. Please do not reply directly to this message.</p>
                    <p>&copy; {DateTime.Now.Year} Invoqs. All rights reserved.</p>
                </div>
            </body>
            </html>";
    }

    public async Task<EmailResponseDto> SendStatementEmailAsync(StatementDTO statement, byte[] pdfData, List<string> recipientEmails)
    {
        try
        {
            _logger.LogInformation("Starting to send statement email for Statement ID: {StatementId}", statement.Id);

            if (statement == null)
            {
                _logger.LogWarning("Statement is null");
                return new EmailResponseDto
                {
                    Success = false,
                    ErrorMessage = "Statement not found"
                };
            }

            if (recipientEmails == null || !recipientEmails.Any() || recipientEmails.All(e => string.IsNullOrWhiteSpace(e)))
            {
                _logger.LogWarning("No valid recipient emails provided for Statement ID: {StatementId}", statement.Id);
                return new EmailResponseDto
                {
                    Success = false,
                    ErrorMessage = "No valid recipient emails provided"
                };
            }

            var emailMessage = new EmailMessageDto
            {
                ToEmail = recipientEmails[0],
                ToName = "Accountant",
                BccEmails = recipientEmails.Skip(1).ToList(),
                Subject = $"Κατάσταση Λογιστηρίου #{statement.StatementNumber}",
                HtmlBody = GenerateStatementEmailHtml(statement),
                AttachmentData = pdfData,
                AttachmentFileName = $"Statement_{statement.StatementNumber}.pdf"
            };

            return await SendEmailWithRetryAsync(emailMessage, 3);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send statement email for Statement ID: {StatementId}", statement?.Id);
            return new EmailResponseDto
            {
                Success = false,
                ErrorMessage = $"Failed to send email: {ex.Message}"
            };
        }
    }

    private string GenerateStatementEmailHtml(StatementDTO statement)
    {
        return $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset='utf-8'>
                <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background-color: #3b82f6; color: white; padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }}
                    .content {{ background-color: #f9fafb; padding: 30px; border: 1px solid #e5e7eb; }}
                    .statement-details {{ background-color: white; padding: 20px; border-radius: 8px; margin: 20px 0; }}
                    .detail-row {{ display: flex; justify-content: space-between; padding: 10px 0; border-bottom: 1px solid #e5e7eb; }}
                    .detail-label {{ font-weight: bold; color: #6b7280; }}
                    .detail-value {{ color: #111827; }}
                    .amount {{ font-size: 24px; font-weight: bold; color: #3b82f6; }}
                    .footer {{ background-color: #f3f4f6; padding: 20px; text-align: center; font-size: 12px; color: #6b7280; border-radius: 0 0 8px 8px; }}
                    .document-icon {{ font-size: 48px; }}
                </style>
            </head>
            <body>
                <div class='header'>
                    <div class='document-icon'>📊</div>
                    <h1>Κατάσταση Λογιστηρίου</h1>
                </div>
                <div class='content'>
                    <p>Η κατάσταση λογιστηρίου είναι έτοιμη.</p>

                    <div class='statement-details'>
                        <div class='detail-row'>
                            <span class='detail-label'>Αριθμός Κατάστασης:</span>&nbsp;
                            <span class='detail-value'>{statement.StatementNumber}</span>
                        </div>
                        <div class='detail-row'>
                            <span class='detail-label'>Περίοδος:</span>&nbsp;
                            <span class='detail-value'>{statement.StartDate:dd/MM/yyyy} - {statement.EndDate:dd/MM/yyyy}</span>
                        </div>
                        <div class='detail-row'>
                            <span class='detail-label'>Συνολικό Ποσό:</span>&nbsp;
                            <span class='detail-value amount'>€{statement.TotalAmount:N2}</span>
                        </div>
                        <div class='detail-row'>
                            <span class='detail-label'>Αριθμός Τιμολογίων:</span>&nbsp;
                            <span class='detail-value'>{statement.InvoiceCount}</span>
                        </div>
                        {(statement.CancelledInvoiceCount > 0 ? $@"
                        <div class='detail-row'>
                            <span class='detail-label'>Ακυρωμένα Τιμολόγια:</span>&nbsp;
                            <span class='detail-value'>{statement.CancelledInvoiceCount}</span>
                        </div>" : "")}
                    </div>

                    <p>Η πλήρης κατάσταση είναι συνημμένη σε αυτό το email.</p>
                    <p>Με εκτίμηση,<br>ANDREAS SAVVA SERVICES COMPANY LTD</p>
                </div>
                <div class='footer'>
                    <p>This is an automated email. Please do not reply directly to this message.</p>
                    <p>&copy; {DateTime.Now.Year} Invoqs. All rights reserved.</p>
                </div>
            </body>
            </html>";
    }

    public async Task<EmailResponseDto> SendCustomerStatementEmailAsync(CustomerStatementDTO statement, byte[] pdfData, List<string> recipientEmails)
    {
        try
        {
            _logger.LogInformation("Sending customer statement email for Statement ID: {StatementId}", statement.Id);

            if (statement == null)
                return new EmailResponseDto { Success = false, ErrorMessage = "Statement not found" };

            if (recipientEmails == null || !recipientEmails.Any() || recipientEmails.All(e => string.IsNullOrWhiteSpace(e)))
                return new EmailResponseDto { Success = false, ErrorMessage = "No valid recipient emails provided" };

            var emailMessage = new EmailMessageDto
            {
                ToEmail = recipientEmails[0],
                ToName = statement.CustomerName,
                BccEmails = recipientEmails.Skip(1).ToList(),
                Subject = $"Κατάσταση Πελάτη #{statement.StatementNumber} - {statement.CustomerName}",
                HtmlBody = GenerateCustomerStatementEmailHtml(statement),
                AttachmentData = pdfData,
                AttachmentFileName = $"{statement.StatementNumber}.pdf"
            };

            return await SendEmailWithRetryAsync(emailMessage, 3);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send customer statement email for Statement ID: {StatementId}", statement?.Id);
            return new EmailResponseDto { Success = false, ErrorMessage = $"Failed to send email: {ex.Message}" };
        }
    }

    private string GenerateCustomerStatementEmailHtml(CustomerStatementDTO statement)
    {
        return $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset='utf-8'>
                <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background-color: #3b82f6; color: white; padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }}
                    .content {{ background-color: #f9fafb; padding: 30px; border: 1px solid #e5e7eb; }}
                    .details {{ background-color: white; padding: 20px; border-radius: 8px; margin: 20px 0; }}
                    .detail-row {{ display: flex; justify-content: space-between; padding: 10px 0; border-bottom: 1px solid #e5e7eb; }}
                    .detail-label {{ font-weight: bold; color: #6b7280; }}
                    .outstanding {{ font-size: 22px; font-weight: bold; color: #dc2626; }}
                    .footer {{ background-color: #f3f4f6; padding: 20px; text-align: center; font-size: 12px; color: #6b7280; border-radius: 0 0 8px 8px; }}
                </style>
            </head>
            <body>
                <div class='header'>
                    <h1>Κατάσταση Πελάτη</h1>
                    <p>{statement.CustomerName}</p>
                </div>
                <div class='content'>
                    <div class='details'>
                        <div class='detail-row'>
                            <span class='detail-label'>Αριθμός Κατάστασης:</span>
                            <span>{statement.StatementNumber}</span>
                        </div>
                        <div class='detail-row'>
                            <span class='detail-label'>Περίοδος:</span>
                            <span>{statement.StartDate:dd/MM/yyyy} - {statement.EndDate:dd/MM/yyyy}</span>
                        </div>
                        <div class='detail-row'>
                            <span class='detail-label'>Σύνολο Τιμολογίων:</span>
                            <span>€{statement.TotalInvoiced:N2}</span>
                        </div>
                        {(statement.TotalPaid > 0 ? $@"<div class='detail-row'>
                            <span class='detail-label'>Πληρωμένο:</span>
                            <span style='color:#16a34a'>€{statement.TotalPaid:N2}</span>
                        </div>" : "")}
                        <div class='detail-row'>
                            <span class='detail-label'>Υπόλοιπο:</span>
                            <span class='outstanding'>€{statement.OutstandingBalance:N2}</span>
                        </div>
                    </div>
                    <p>Η πλήρης κατάσταση είναι συνημμένη σε αυτό το email.</p>
                    <p>Με εκτίμηση,<br>A. SAVVA SERVICES COMPANY LTD</p>
                </div>
                <div class='footer'>
                    <p>This is an automated email. Please do not reply directly to this message.</p>
                    <p>&copy; {DateTime.Now.Year} Invoqs. All rights reserved.</p>
                </div>
            </body>
            </html>";
    }

    public async Task<EmailResponseDto> SendPayslipEmailAsync(PayslipDTO payslip, byte[] pdfData, List<string> recipientEmails)
    {
        try
        {
            _logger.LogInformation("Sending payslip email for Payslip ID: {PayslipId}", payslip?.Id);

            if (payslip == null)
                return new EmailResponseDto { Success = false, ErrorMessage = "Payslip not found" };

            if (recipientEmails == null || !recipientEmails.Any() || recipientEmails.All(e => string.IsNullOrWhiteSpace(e)))
                return new EmailResponseDto { Success = false, ErrorMessage = "No valid recipient emails provided" };

            var emailMessage = new EmailMessageDto
            {
                ToEmail = recipientEmails[0],
                ToName = payslip.EmployeeName,
                BccEmails = recipientEmails.Skip(1).ToList(),
                Subject = $"Κατάσταση Μισθοδοσίας - {payslip.PeriodDisplayName}",
                HtmlBody = GeneratePayslipEmailHtml(payslip),
                AttachmentData = pdfData,
                AttachmentFileName = $"{payslip.PayslipNumber}.pdf"
            };

            return await SendEmailWithRetryAsync(emailMessage, 3);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send payslip email for Payslip ID: {PayslipId}", payslip?.Id);
            return new EmailResponseDto { Success = false, ErrorMessage = $"Failed to send email: {ex.Message}" };
        }
    }

    private string GeneratePayslipEmailHtml(PayslipDTO payslip)
    {
        return $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset='utf-8'>
                <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background-color: #3b82f6; color: white; padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }}
                    .content {{ background-color: #f8f9fa; padding: 30px; border-radius: 0 0 8px 8px; }}
                    .summary {{ background-color: white; padding: 20px; border-radius: 8px; margin: 20px 0; }}
                    .row {{ display: flex; justify-content: space-between; padding: 8px 0; border-bottom: 1px solid #e9ecef; }}
                    .total {{ font-weight: bold; font-size: 1.1em; color: #198754; border-bottom: none; }}
                    .footer {{ text-align: center; color: #6c757d; font-size: 0.85em; margin-top: 20px; }}
                </style>
            </head>
            <body>
                <div class='header'>
                    <h2>Κατάσταση Μισθοδοσίας</h2>
                    <p>{payslip.PeriodDisplayName}</p>
                </div>
                <div class='content'>
                    <p>Αγαπητέ/ή {payslip.EmployeeName},</p>
                    <p>Επισυνάπτεται η κατάσταση μισθοδοσίας σας για {payslip.PeriodDisplayName}.</p>
                    <div class='summary'>
                        <div class='row'><span>Μικτός Μισθός:</span><span>&euro;{payslip.BasicSalary:N2}</span></div>
                        <div class='row'><span>Σύνολο Αποκοπών:</span><span>&euro;{payslip.TotalEmployeeDeductions:N2}</span></div>
                        <div class='row total'><span>Καθαρές Απολαβές:</span><span>&euro;{payslip.TotalPayable:N2}</span></div>
                    </div>
                    <p>Για οποιαδήποτε απορία, επικοινωνήστε μαζί μας.</p>
                </div>
                <div class='footer'>
                    <p>Αυτό είναι αυτοματοποιημένο email. Παρακαλώ μην απαντήσετε απευθείας.</p>
                    <p>&copy; {DateTime.Now.Year} A. SAVVA SERVICES COMPANY LTD</p>
                </div>
            </body>
            </html>";
    }

    public async Task<EmailResponseDto> SendInvoiceCancelledEmailAsync(InvoiceDTO invoice)
    {
        try
        {
            _logger.LogInformation("Starting to send invoice cancellation email for Invoice ID: {InvoiceId}", invoice.Id);

            // Validate invoice
            if (invoice == null)
            {
                _logger.LogWarning("Invoice is null");
                return new EmailResponseDto
                {
                    Success = false,
                    ErrorMessage = "Invoice not found"
                };
            }

            // Validate customer has email
            if (string.IsNullOrWhiteSpace(invoice.CustomerEmail))
            {
                _logger.LogWarning("Customer has no email address for Invoice ID: {InvoiceId}", invoice.Id);
                return new EmailResponseDto
                {
                    Success = false,
                    ErrorMessage = "Customer has no email address"
                };
            }

            // Build email message
            var emailMessage = new EmailMessageDto
            {
                ToEmail = invoice.CustomerEmail,
                ToName = invoice.CustomerName,
                Subject = $"Ακύρωση Τιμολογίου #{invoice.InvoiceNumber}",
                HtmlBody = GenerateInvoiceCancelledEmailHtml(invoice)
            };

            // Send email with retry logic (no PDF attachment for cancellations)
            return await SendEmailWithRetryAsync(emailMessage, 3);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send invoice cancellation email for Invoice ID: {InvoiceId}", invoice?.Id);
            return new EmailResponseDto
            {
                Success = false,
                ErrorMessage = $"Failed to send email: {ex.Message}"
            };
        }
    }

    private string GenerateInvoiceCancelledEmailHtml(InvoiceDTO invoice)
    {
        // Format cancellation reason and notes
        var reasonSection = !string.IsNullOrWhiteSpace(invoice.CancellationReason)
            ? $@"<div class='detail-row'>
                    <span class='detail-label'>Λόγος Ακύρωσης:</span>
                    <span class='detail-value'>{TranslateCancellationReason(invoice.CancellationReason)}</span>
                </div>"
            : "";

        var notesSection = !string.IsNullOrWhiteSpace(invoice.CancellationNotes)
            ? $@"<div class='notes-section'>
                    <p class='notes-label'>Σημειώσεις:</p>
                    <p class='notes-text'>{invoice.CancellationNotes}</p>
                </div>"
            : "";

        return $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset='utf-8'>
                <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background-color: #ef4444; color: white; padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }}
                    .content {{ background-color: #f9fafb; padding: 30px; border: 1px solid #e5e7eb; }}
                    .invoice-details {{ background-color: white; padding: 20px; border-radius: 8px; margin: 20px 0; }}
                    .detail-row {{ display: flex; justify-content: space-between; padding: 10px 0; border-bottom: 1px solid #e5e7eb; }}
                    .detail-label {{ font-weight: bold; color: #6b7280; }}
                    .detail-value {{ color: #111827; }}
                    .amount {{ font-size: 24px; font-weight: bold; color: #ef4444; text-decoration: line-through; }}
                    .footer {{ background-color: #f3f4f6; padding: 20px; text-align: center; font-size: 12px; color: #6b7280; border-radius: 0 0 8px 8px; }}
                    .cancel-icon {{ font-size: 48px; color: white; }}
                    .notes-section {{ background-color: #fef2f2; padding: 15px; border-radius: 6px; margin: 20px 0; border-left: 4px solid #ef4444; }}
                    .notes-label {{ font-weight: bold; color: #991b1b; margin: 0 0 8px 0; }}
                    .notes-text {{ color: #7f1d1d; margin: 0; white-space: pre-wrap; }}
                    .alert-box {{ background-color: #fee2e2; border: 1px solid #fecaca; padding: 15px; border-radius: 6px; margin: 20px 0; }}
                    .alert-box p {{ margin: 0; color: #991b1b; }}
                </style>
            </head>
            <body>
                <div class='header'>
                    <div class='cancel-icon'>✕</div>
                    <h1>Ακύρωση Τιμολογίου</h1>
                </div>
                <div class='content'>
                    <p>Αγαπητέ/ή {invoice.CustomerName},</p>
                    <p>Σας ενημερώνουμε ότι το τιμολόγιο #{invoice.InvoiceNumber} έχει ακυρωθεί.</p>
                    
                    <div class='invoice-details'>
                        <div class='detail-row'>
                            <span class='detail-label'>Αριθμός Τιμολογίου:</span>
                            <span class='detail-value'>{invoice.InvoiceNumber}</span>
                        </div>
                        <div class='detail-row'>
                            <span class='detail-label'>Ημερομηνία Τιμολογίου:</span>
                            <span class='detail-value'>{invoice.CreatedDate:dd/MM/yyyy}</span>
                        </div>
                        <div class='detail-row'>
                            <span class='detail-label'>Ημερομηνία Ακύρωσης:</span>
                            <span class='detail-value'>{(invoice.CancelledDate.HasValue ? invoice.CancelledDate.Value.ToString("dd/MM/yyyy") : DateTime.UtcNow.ToString("dd/MM/yyyy"))}</span>
                        </div>
                        {reasonSection}
                        <div class='detail-row'>
                            <span class='detail-label'>Ποσό Τιμολογίου:</span>
                            <span class='detail-value amount'>€{invoice.Total:N2}</span>
                        </div>
                    </div>
                    
                    {notesSection}
                    
                    <div class='alert-box'>
                        <p><strong>Σημαντικό:</strong> Αυτό το τιμολόγιο δεν είναι πλέον έγκυρο και δεν απαιτείται πληρωμή.</p>
                    </div>
                    
                    <p>Εάν έχετε οποιεσδήποτε ερωτήσεις σχετικά με αυτή την ακύρωση, μη διστάσετε να επικοινωνήσετε μαζί μας.</p>
                    <p>Με εκτίμηση,<br>ANDREAS SAVVA SERVICES COMPANY LTD</p>
                </div>
                <div class='footer'>
                    <p>Αυτό είναι ένα αυτοματοποιημένο email. Παρακαλώ μην απαντήσετε απευθείας σε αυτό το μήνυμα.</p>
                    <p>&copy; {DateTime.Now.Year} Invoqs. Με επιφύλαξη παντός δικαιώματος.</p>
                </div>
            </body>
            </html>";
    }

    public async Task<EmailResponseDto> SendCustomEmailAsync(string toEmail, string toName, string subject, string body, string language = "el")
    {
        if (string.IsNullOrWhiteSpace(toEmail))
            return new EmailResponseDto { Success = false, ErrorMessage = "No email address provided" };

        var emailMessage = new EmailMessageDto
        {
            ToEmail = toEmail,
            ToName = toName,
            Subject = subject,
            HtmlBody = GenerateCustomEmailHtml(toName, body, language)
        };

        return await SendEmailWithRetryAsync(emailMessage, 3);
    }

    private string GenerateCustomEmailHtml(string recipientName, string plainTextBody, string language)
    {
        var encodedBody = System.Net.WebUtility.HtmlEncode(plainTextBody).Replace("\n", "<br>");
        var encodedName = System.Net.WebUtility.HtmlEncode(recipientName);

        var isGreek = language != "en";
        var greeting = isGreek ? $"Αγαπητέ/ή {encodedName}," : $"Dear {encodedName},";
        var signOff = isGreek ? "Με εκτίμηση," : "Kind regards,";
        var footerNote = isGreek
            ? "Αυτό είναι ένα αυτοματοποιημένο email. Παρακαλώ μην απαντήσετε απευθείας σε αυτό το μήνυμα."
            : "This is an automated email. Please do not reply directly to this message.";
        var copyright = isGreek ? "Με επιφύλαξη παντός δικαιώματος." : "All rights reserved.";

        return $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset='utf-8'>
                <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background-color: #2563eb; color: white; padding: 30px; text-align: center; border-radius: 8px 8px 0 0; }}
                    .content {{ background-color: #f9fafb; padding: 30px; border: 1px solid #e5e7eb; }}
                    .body-text {{ background-color: white; padding: 20px; border-radius: 8px; margin: 20px 0; line-height: 1.8; }}
                    .footer {{ background-color: #f3f4f6; padding: 20px; text-align: center; font-size: 12px; color: #6b7280; border-radius: 0 0 8px 8px; }}
                </style>
            </head>
            <body>
                <div class='header'>
                    <h1>Invoqs</h1>
                </div>
                <div class='content'>
                    <p>{greeting}</p>
                    <div class='body-text'>{encodedBody}</div>
                    <p>{signOff}<br>ANDREAS SAVVA SERVICES COMPANY LTD</p>
                </div>
                <div class='footer'>
                    <p>{footerNote}</p>
                    <p>&copy; {DateTime.Now.Year} Invoqs. {copyright}</p>
                </div>
            </body>
            </html>";
    }

    private string TranslateCancellationReason(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) return "Δεν καθορίστηκε";

        return reason switch
        {
            "Customer Request" => "Αίτημα Πελάτη",
            "Service Not Completed" => "Υπηρεσία Δεν Ολοκληρώθηκε",
            "Pricing Error" => "Λάθος Τιμολόγησης",
            "Duplicate Invoice" => "Διπλό Τιμολόγιο",
            "Other" => "Άλλο",
            _ => reason // Return as-is if custom text or not found
        };
    }
}