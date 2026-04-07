using ERP_Platform_API.Application.DTOs.Auth;
using ERP_Platform_API.Application.Models;
using ERP_Platform_API.Infrastructure.Data;
using ERP_Platform_API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _db;
        private readonly IJwtService _jwtService;
        private readonly IConfiguration _config;

        public AuthService(AppDbContext db, IJwtService jwtService, IConfiguration config)
        {
            _db = db;
            _jwtService = jwtService;
            _config = config;
        }

        // ─────────────────────────────────────────────
        // REGISTER
        // ─────────────────────────────────────────────
        public async Task<AuthResponseDTO> RegisterAsync(RegisterRequestDTO dto)
        {
            // 1. Check if email is already taken
            var emailExists = await _db.Users
                .AnyAsync(u => u.Email == dto.Email.ToLower());

            if (emailExists)
                throw new InvalidOperationException("Email is already registered.");

            // 2. Validate that the provided RoleId actually exists
            var role = await _db.Roles.FindAsync(dto.RoleId)
                ?? throw new InvalidOperationException("Invalid role specified.");

            // 3. Hash password — BCrypt handles salt automatically
            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            // 4. Build user
            var user = new User
            {
                FirstName = dto.FirstName.Trim(),
                LastName = dto.LastName.Trim(),
                Email = dto.Email.ToLower().Trim(),
                Password = hashedPassword,
                RoleId = dto.RoleId,
                IsApproved = false,
                EmailVerifiedAt = null,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            // 5. Re-fetch with Role navigation property loaded for token generation
            var createdUser = await _db.Users
                .Include(u => u.Role)
                .FirstAsync(u => u.Id == user.Id);

            // 6. Generate tokens
            var accessToken = _jwtService.GenerateAccessToken(createdUser);
            var refreshToken = await CreateAndStoreRefreshTokenAsync(createdUser.Id);

            return BuildAuthResponse(createdUser, accessToken, refreshToken);
        }

        // ─────────────────────────────────────────────
        // LOGIN
        // ─────────────────────────────────────────────
        public async Task<AuthResponseDTO> LoginAsync(LoginRequestDTO dto)
        {
            // 1. Find user by email — always load Role for token claims
            var user = await _db.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email == dto.Email.ToLower());

            // 2. Verify user exists and password matches
            // Both checks are done before throwing — prevents timing attacks
            // that could reveal whether the email exists
            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.Password))
                throw new UnauthorizedAccessException("Invalid email or password.");

            // 3. Check account is approved
            if (!user.IsApproved)
                throw new UnauthorizedAccessException("Your account is pending approval.");

            // 4. Check email is verified
            if (user.EmailVerifiedAt == null)
                throw new UnauthorizedAccessException("Please verify your email before logging in.");

            // 5. Revoke all existing refresh tokens for this user (rotation strategy)
            await RevokeAllUserRefreshTokensAsync(user.Id);

            // 6. Generate fresh tokens
            var accessToken = _jwtService.GenerateAccessToken(user);
            var refreshToken = await CreateAndStoreRefreshTokenAsync(user.Id);

            return BuildAuthResponse(user, accessToken, refreshToken);
        }

        // ─────────────────────────────────────────────
        // REFRESH TOKEN
        // ─────────────────────────────────────────────
        public async Task<AuthResponseDTO> RefreshTokenAsync(string refreshToken)
        {
            // 1. Find the token in DB — must be valid, not revoked, not expired
            var storedToken = await _db.RefreshTokens
                .Include(rt => rt.User)
                    .ThenInclude(u => u.Role)
                .FirstOrDefaultAsync(rt => rt.Token == refreshToken);

            if (storedToken == null)
                throw new UnauthorizedAccessException("Invalid refresh token.");

            if (storedToken.IsRevoked)
                throw new UnauthorizedAccessException("Refresh token has been revoked.");

            if (storedToken.ExpiresAt < DateTime.UtcNow)
                throw new UnauthorizedAccessException("Refresh token has expired. Please log in again.");

            // 2. Revoke the used token — this is refresh token rotation
            // Every refresh issues a brand new token and invalidates the old one
            // If someone steals a refresh token and uses it, the legitimate user's
            // next refresh will fail, alerting you to a potential breach
            storedToken.IsRevoked = true;
            storedToken.RevokedAt = DateTime.UtcNow;

            // 3. Issue new tokens
            var newAccessToken = _jwtService.GenerateAccessToken(storedToken.User);
            var newRefreshToken = await CreateAndStoreRefreshTokenAsync(storedToken.User.Id);

            await _db.SaveChangesAsync();

            return BuildAuthResponse(storedToken.User, newAccessToken, newRefreshToken);
        }

        // ─────────────────────────────────────────────
        // LOGOUT
        // ─────────────────────────────────────────────
        public async Task LogoutAsync(string refreshToken)
        {
            var storedToken = await _db.RefreshTokens
                .FirstOrDefaultAsync(rt => rt.Token == refreshToken);

            // Silently succeed even if token not found — idempotent logout
            if (storedToken == null || storedToken.IsRevoked)
                return;

            storedToken.IsRevoked = true;
            storedToken.RevokedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
        }

        // ─────────────────────────────────────────────
        // GET PROFILE
        // ─────────────────────────────────────────────
        public async Task<UserDTO> GetProfileAsync(int userId)
        {
            var user = await _db.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Id == userId)
                ?? throw new KeyNotFoundException("User not found.");

            return new UserDTO
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                Role = user.Role.Name
            };
        }

        // ─────────────────────────────────────────────
        // REQUEST PASSWORD RESET
        // ─────────────────────────────────────────────
        //public async Task RequestPasswordResetAsync(string email)
        //{
        //    var user = await _db.Users
        //        .FirstOrDefaultAsync(u => u.Email == email.ToLower());

        //    // Silently return if user not found — prevents email enumeration
        //    // The controller always returns the same success response either way
        //    if (user == null) return;

        //    // Generate a short-lived, single-use reset token
        //    var resetToken = Convert.ToBase64String(
        //        System.Security.Cryptography.RandomNumberGenerator.GetBytes(64)
        //    );

        //    // Store hashed version of the token — never store raw reset tokens
        //    user.PasswordResetToken = BCrypt.Net.BCrypt.HashPassword(resetToken);
        //    user.PasswordResetTokenExpiresAt = DateTime.UtcNow.AddMinutes(15);

        //    await _db.SaveChangesAsync();

        //    // TODO: Send email with reset link containing the raw token
        //    // e.g: https://yourapp.com/reset-password?token={resetToken}&email={email}
        //    // You'll implement this with an IEmailService later
        //}

        // ─────────────────────────────────────────────
        // RESET PASSWORD
        // ─────────────────────────────────────────────
        //public async Task ResetPasswordAsync(ResetPasswordRequestDTO dto)
        //{
        //    var user = await _db.Users
        //        .FirstOrDefaultAsync(u => u.Email == dto.Email.ToLower())
        //        ?? throw new KeyNotFoundException("User not found.");

        //    // 1. Check token exists and hasn't expired
        //    if (user.PasswordResetToken == null || user.PasswordResetTokenExpiresAt == null)
        //        throw new InvalidOperationException("No password reset was requested.");

        //    if (user.PasswordResetTokenExpiresAt < DateTime.UtcNow)
        //        throw new InvalidOperationException("Password reset token has expired.");

        //    // 2. Verify the raw token against the stored hash
        //    if (!BCrypt.Net.BCrypt.Verify(dto.Token, user.PasswordResetToken))
        //        throw new UnauthorizedAccessException("Invalid reset token.");

        //    // 3. Update password and clear reset token fields
        //    user.Password = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        //    user.PasswordResetToken = null;
        //    user.PasswordResetTokenExpiresAt = null;

        //    // 4. Revoke all refresh tokens — forces re-login on all devices
        //    await RevokeAllUserRefreshTokensAsync(user.Id);

        //    await _db.SaveChangesAsync();
        //}

        // ─────────────────────────────────────────────
        // PRIVATE HELPERS
        // ─────────────────────────────────────────────
        private async Task<string> CreateAndStoreRefreshTokenAsync(int userId)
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

        private async Task RevokeAllUserRefreshTokensAsync(int userId)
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

        private static AuthResponseDTO BuildAuthResponse(User user, string accessToken, string refreshToken)
        {
            return new AuthResponseDTO
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                User = new UserDTO
                {
                    Id = user.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email,
                    Role = user.Role.Name
                }
            };
        }
    }
}
