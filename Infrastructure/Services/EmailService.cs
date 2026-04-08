using ERP_Platform_API.Application.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace ERP_Platform_API.Infrastructure.Services
{
    public class EmailService : IEmailService
    {
        private readonly ILogger<EmailService> _logger;
        private readonly string _senderName;
        private readonly string _senderEmail;
        private readonly string _smtpHost;
        private readonly int _smtpPort;
        private readonly string _smtpUsername;
        private readonly string _smtpPassword;

        public EmailService(IConfiguration config, ILogger<EmailService> logger)
        {
            _logger = logger;
            _senderName = config["EmailsSettings:Username"]!;
            _senderEmail = config["EmailsSettings:EmailFrom"]!;
            _smtpHost = config["EmailsSettings:SmtpHost"]!;
            _smtpPort = int.Parse(config["EmailsSettings:SmtpPort"]!);
            _smtpUsername = config["EmailsSettings:Username"]!;
            _smtpPassword = config["EmailsSettings:EmailPassword"]!;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string body, bool isHtml = true)
        {
            try {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(_senderName, _senderEmail));
                message.To.Add(new MailboxAddress("", toEmail));
                message.Subject = subject;

                var bodyBuilder = new BodyBuilder();
                if (isHtml)
                    bodyBuilder.HtmlBody = body;
                else
                    bodyBuilder.TextBody = body;

                message.Body = bodyBuilder.ToMessageBody();

                using var client = new SmtpClient();

                await client.ConnectAsync(_smtpHost, _smtpPort, SecureSocketOptions.None);
                await client.AuthenticateAsync(_smtpUsername, _smtpPassword);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {ToEmail}", toEmail);
                throw;
            }
        }

        // Function to Send Verification Emails
        public async Task SendVerificationEmailAsync(string toEmail, string firstName, string rawToken)
        {
            var encodedToken = Uri.EscapeDataString(rawToken);
            var verifyUrl = $"http://localhost:5062/api/auth/verify-email?token={encodedToken}&email={Uri.EscapeDataString(toEmail)}";

            var body = $"""
                <html>
                <body style="font-family: Arial, sans-serif; color: #333;">
                    <h2>Hi {firstName}, welcome to ERP Platform!</h2>
                    <p>Please verify your email address by clicking the button below.</p>
                    <p>This link expires in <strong>24 hours</strong>.</p>
                    <a href="{verifyUrl}"
                        style="display:inline-block;padding:12px 24px;background:#4F46E5;
                                color:#fff;text-decoration:none;border-radius:6px;font-weight:bold;">
                        Verify Email
                    </a>
                    <p style="margin-top:16px;font-size:13px;color:#888;">
                        If you didn't create this account, you can safely ignore this email.
                    </p>
                </body>
                </html>
            """;

            await SendEmailAsync(toEmail, "Verify your email – ERP Platform", body);
        }

        // Function to Send Password Reset Emails
        public async Task SendPasswordResetEmailAsync(string toEmail, string firstName, string rawToken)
        {
            var encodedToken = Uri.EscapeDataString(rawToken);
            var resetUrl = $"http://localhost:5062/api/auth/reset-password?token={encodedToken}&email={Uri.EscapeDataString(toEmail)}";

            var body = $"""
                <html>
                    <body style="font-family: Arial, sans-serif; color: #333;">
                        <h2>Hi {firstName}, reset your password</h2>
                        <p>We received a request to reset the password for your account.</p>
                        <p>This link expires in <strong>15 minutes</strong>.</p>
                        <a href="{resetUrl}"
                           style="display:inline-block;padding:12px 24px;background:#DC2626;
                                  color:#fff;text-decoration:none;border-radius:6px;font-weight:bold;">
                           Reset Password
                        </a>
                        <p style="margin-top:16px;font-size:13px;color:#888;">
                            If you didn't request this, you can safely ignore this email.
                        </p>
                    </body>
                </html>
            """;

            await SendEmailAsync(toEmail, "Reset your password – ERP Platform", body);
        }
    }
}