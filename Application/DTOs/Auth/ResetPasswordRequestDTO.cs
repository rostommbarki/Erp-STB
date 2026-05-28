namespace ERP_Platform_API.Application.DTOs.Auth
{
    public class ResetPasswordRequestDTO
    {
        public string NewPassword { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
