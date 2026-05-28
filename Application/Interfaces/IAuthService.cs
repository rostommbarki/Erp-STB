using System.Security.Claims;
using ERP_Platform_API.Application.DTOs.Auth;

namespace ERP_Platform_API.Services.Interfaces
{
    public interface IAuthService
    {
        Task<AuthResponseDTO> RegisterAsync(RegisterRequestDTO dto);
        Task<AuthResponseDTO> LoginAsync(LoginRequestDTO dto);
        Task<AuthResponseDTO> RefreshTokenAsync();
        Task<object> LogoutAsync(string refreshToken);
        Task<UserDTO> GetProfileAsync(int userId);
        Task<object> GetMeAsync(ClaimsPrincipal userClaims);
        Task<object> VerifyEmailAsync(string token, string email);
        Task<object> ResendEmailVerificationAsync(string Email);
        Task<object> RequestPasswordResetAsync(string email);
        Task<object> ResetPasswordAsync(string token, string email, ResetPasswordRequestDTO dto);
        Task<object> VerifyResetTokenAsync(string token, string email);
    }
}
