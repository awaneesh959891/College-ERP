using System.Net;
using System.Net.Mail;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Infrastructure.Identity.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CollegeERP.Infrastructure.Identity.Services;

public sealed class EmailSenderService(
    IOptions<EmailOptions> emailOptions,
    IHostEnvironment hostEnvironment,
    ILogger<EmailSenderService> logger) : IEmailSenderService
{
    public async Task SendEmailAsync(
        string toEmail,
        string subject,
        string htmlBody,
        string plainTextBody,
        CancellationToken cancellationToken = default)
    {
        var options = emailOptions.Value;
        if (string.IsNullOrWhiteSpace(options.SmtpHost))
        {
            if (hostEnvironment.IsDevelopment())
            {
                logger.LogInformation(
                    "SMTP not configured; security email captured in Development log. To={Email}, Subject={Subject}, Body={Body}",
                    toEmail,
                    subject,
                    plainTextBody);
            }
            else
            {
                logger.LogWarning(
                    "SMTP is not configured; unable to deliver security email to {Email} with subject {Subject}.",
                    toEmail,
                    subject);
            }

            return;
        }

        using var message = new MailMessage
        {
            From = new MailAddress(options.FromAddress, options.FromName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        message.To.Add(toEmail);

        using var client = new SmtpClient(options.SmtpHost.Trim(), options.SmtpPort)
        {
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
            EnableSsl = options.UseSsl,
            Timeout = 15000
        };

        if (!string.IsNullOrWhiteSpace(options.Username))
        {
            var username = options.Username.Trim();
            var password = options.Password ?? string.Empty;
            if (options.SmtpHost.Contains("gmail", StringComparison.OrdinalIgnoreCase))
            {
                password = password.Replace(" ", string.Empty, StringComparison.Ordinal);
            }

            client.Credentials = new NetworkCredential(username, password);
        }

        await client.SendMailAsync(message, cancellationToken);
        logger.LogInformation("Email delivered via SMTP to {Email} with subject {Subject}.", toEmail, subject);
    }
}
