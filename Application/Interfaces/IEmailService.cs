namespace ERP_Platform_API.Application.Interfaces
{
    public interface IEmailService
    {
        Task SendEmailAsync(string toEmail, string subject, string body, bool isHtml = true);
        Task SendVerificationEmailAsync(string toEmail, string firstName, string rawToken);
        Task SendPasswordResetEmailAsync(string toEmail, string firstName, string rawToken);
        Task SendNewAccountEmailAsync(string toEmail, string firstName, string password);
    }
}
