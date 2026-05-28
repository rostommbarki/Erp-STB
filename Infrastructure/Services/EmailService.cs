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
            var resetUrl = $"http://localhost:4200/reset-password?token={Uri.EscapeDataString(encodedToken)}&email={Uri.EscapeDataString(toEmail)}";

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

        public async Task SendNewAccountEmailAsync(string toEmail, string firstName, string password)
        {
            var loginUrl = "http://localhost:5062/login"; // Placeholder URL

            var body = $"""
                <html>
                <body style="font-family: Arial, sans-serif; color: #333;">
                    <div style="max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #eee; border-radius: 10px;">
                        <h2 style="color: #4F46E5;">Welcome to ERP Platform!</h2>
                        <p>Hi {firstName},</p>
                        <p>Your account has been successfully created. You can now log in using the credentials below:</p>
                        
                        <div style="background-color: #f9fafb; padding: 15px; border-radius: 8px; margin: 20px 0;">
                            <p style="margin: 5px 0;"><strong>Email:</strong> {toEmail}</p>
                            <p style="margin: 5px 0;"><strong>Password:</strong> <code style="background: #e5e7eb; padding: 2px 4px; border-radius: 4px;">{password}</code></p>
                        </div>

                        <p>We recommend that you change your password after your first login.</p>
                        
                        <a href="{loginUrl}" 
                           style="display:inline-block; padding:12px 24px; background: #4F46E5; color: #fff; text-decoration: none; border-radius: 6px; font-weight: bold;">
                            Go to Dashboard
                        </a>

                        <p style="margin-top: 30px; font-size: 12px; color: #9ca3af;">
                            If you have any questions, please contact your HR department.
                        </p>
                    </div>
                </body>
                </html>
            """;

            await SendEmailAsync(toEmail, "Welcome to ERP Platform – Your account details", body);
        }
    }
}