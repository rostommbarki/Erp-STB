using ERP_Platform_API.Domain.Entities;

namespace ERP_Platform_API.Services.Interfaces
{
    public interface IJwtService
    {
        string GenerateAccessToken(User user);
        string GenerateRefreshToken();
        int? ValidateAccessTokenAndGetUserId(string token);
    }
}
