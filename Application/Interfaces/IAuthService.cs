using ERP_Platform_API.Application.DTOs.Auth;

namespace ERP_Platform_API.Services.Interfaces
{
    public interface IAuthService
    {
        Task<AuthResponseDTO> RegisterAsync(RegisterRequestDTO dto);
        Task<AuthResponseDTO> LoginAsync(LoginRequestDTO dto);
        Task<AuthResponseDTO> RefreshTokenAsync(string refreshToken);
        Task LogoutAsync(string refreshToken);
        Task<UserDTO> GetProfileAsync(int userId);

        Task<object> VerifyEmailAsync(string token, string email);

        //Task RequestPasswordResetAsync(string email);
        //Task ResetPasswordAsync(ResetPasswordRequestDTO dto);
    }
}
