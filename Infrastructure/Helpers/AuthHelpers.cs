using ERP_Platform_API.Application.DTOs.Auth;
using ERP_Platform_API.Domain.Entities;
using ERP_Platform_API.Infrastructure.Data;
using ERP_Platform_API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Helpers
{
    public class AuthHelpers(AppDbContext db, IJwtService jwtService, IConfiguration config, IHttpContextAccessor httpContextAccessor)
    {
        private readonly AppDbContext _db = db;
        private readonly IJwtService _jwtService = jwtService;
        private readonly IConfiguration _config = config;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

        // Function to Create a Refresh Token and Store it in DB
        public async Task<string> CreateAndStoreRefreshTokenAsync(int userId)
        {
            var refreshTokenExpiryDays = int.Parse(
                _config["JwtSettings:RefreshTokenExpiryDays"]!
            );

            var rawToken = _jwtService.GenerateRefreshToken();

            var refreshToken = new RefreshToken
            {
                Token = rawToken,
                UserId = userId,
                ExpiresAt = DateTime.UtcNow.AddDays(refreshTokenExpiryDays),
                IsRevoked = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.RefreshTokens.Add(refreshToken);
            await _db.SaveChangesAsync();

            return rawToken;
        }

        // Function to Revoke all Refresh Tokens (mark them as Used = true)
        public async Task RevokeAllUserRefreshTokensAsync(int userId)
        {
            var activeTokens = await _db.RefreshTokens
                .Where(rt => rt.UserId == userId && !rt.IsRevoked)
                .ToListAsync();

            foreach (var token in activeTokens)
            {
                token.IsRevoked = true;
                token.RevokedAt = DateTime.UtcNow;
            }
        }

        // Function to Build Response Ojbect for Auth Methods
        public static AuthResponseDTO BuildAuthResponse(User user, string? accessToken = null, string? refreshToken = null, string? message = null)
        {
            return new AuthResponseDTO
            {
                AccessToken = accessToken ?? string.Empty,
                RefreshToken = refreshToken ?? string.Empty,
                User = new UserDTO
                {
                    Id = user.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email,
                    Role = user.Role.Name
                },
                Message = message
            };
        }

        // Function to Generate an Email Verification Token
        public async Task<(string rawToken, string hashedToken, DateTime expiresAt)> GenerateVerificationToken()
        {
            // Raw Token (this will be sent to user via email)
            var rawToken = Guid.NewGuid().ToString();

            // Hash token (we will store it in the DB)
            var hashedToken = BCrypt.Net.BCrypt.HashPassword(rawToken);

            var expiresAt = DateTime.UtcNow.AddHours(1);

            return (rawToken, hashedToken, expiresAt);
        }

        public void SetAuthCookies(string accessToken, string refreshToken)
        {
            var context = _httpContextAccessor.HttpContext!;

            var accessTokenOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = false,
                SameSite = SameSiteMode.Strict,
                Expires = DateTime.UtcNow.AddMinutes(15)
            };

            var refreshTokenOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = false,
                SameSite = SameSiteMode.Strict,
                Expires = DateTime.UtcNow.AddDays(7),
                Path = "/api/auth"
            };

            context.Response.Cookies.Append("access_token", accessToken, accessTokenOptions);
            context.Response.Cookies.Append("refresh_token", refreshToken, refreshTokenOptions);
        }
    }
}
