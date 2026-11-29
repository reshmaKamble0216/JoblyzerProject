using JobLyzerProject_Models.DTOs;
using JobLyzerProject_Models.Options;
using JobLyzerProject_Services.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace JoblyzerProject_Services.Implementations
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<EmailSettings> settings, ILogger<EmailService> logger)
        {
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task<bool> SendEmailAsync(EmailRequestDto request)
        {
            var cleanPassword = _settings.Password?.Replace(" ", string.Empty);

            if (string.IsNullOrWhiteSpace(_settings.SenderEmail) || string.IsNullOrWhiteSpace(cleanPassword))
            {
                _logger.LogWarning("SMTP credentials are missing in appsettings.json.");
                return false;
            }

            try
            {
                using var client = new SmtpClient(_settings.SmtpServer, _settings.Port)
                {
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(_settings.SenderEmail, cleanPassword),
                    EnableSsl = true,
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    Timeout = 10000
                };

                using var mailMessage = new MailMessage
                {
                    From = new MailAddress(_settings.SenderEmail, _settings.SenderName),
                    Subject = request.Subject,
                    Body = request.HtmlBody,
                    IsBodyHtml = true
                };

                var recipient = string.IsNullOrWhiteSpace(request.ReceiverName)
                    ? new MailAddress(request.ToEmail)
                    : new MailAddress(request.ToEmail, request.ReceiverName);

                mailMessage.To.Add(recipient);

                if (request.CcEmails != null)
                {
                    foreach (var cc in request.CcEmails)
                    {
                        if (!string.IsNullOrWhiteSpace(cc))
                            mailMessage.CC.Add(cc);
                    }
                }

                await client.SendMailAsync(mailMessage);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Email delivery failed for {ToEmail} | Subject: {Subject}", request.ToEmail, request.Subject);
                return false;
            }
        }
    }
}
