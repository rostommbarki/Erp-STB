using ERP_Platform_API.Application.DTOs.Auth;
using ERP_Platform_API.Application.Interfaces;
using ERP_Platform_API.Infrastructure.Data;
using ERP_Platform_API.Infrastructure.Helpers;
using ERP_Platform_API.Services.Interfaces;
using ERP_Platform_API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ERP_Platform_API.Infrastructure.Services
{
    public class AuthService(
        AppDbContext db, 
        IJwtService jwtService, 
        IConfiguration config, 
        IEmailService emailService, 
        ILogger<AuthService> logger,
        IHttpContextAccessor httpContextAccessor
        ) : IAuthService
    {
        private readonly AppDbContext _db = db;
        private readonly IJwtService _jwtService = jwtService;
        private readonly IEmailService _emailService = emailService;
        private readonly ILogger<AuthService> _logger = logger;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly AuthHelpers _authHelpers = new(db, jwtService, config, httpContextAccessor);

        // REGISTER
        public async Task<AuthResponseDTO> RegisterAsync(RegisterRequestDTO dto)
        {
            // Check if email is already taken
            var emailExists = await _db.Users
                .AnyAsync(u => u.Email == dto.Email.ToLower());

            if (emailExists)
                throw new InvalidOperationException("Email is already registered.");

            // Hash password
            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            // Generating Verification Token to store it in DB
            var (rawToken, hashedToken, expiresAt) = await _authHelpers.GenerateVerificationToken();

            // Build user object
            var user = new User
            {
                FirstName = dto.FirstName.Trim(),
                LastName = dto.LastName.Trim(),
                Email = dto.Email.ToLower().Trim(),
                Password = hashedPassword,
                RoleId = 3, // Employee by default when Registering
                IsApproved = false,
                EmailVerifiedAt = null,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

            // Save User To DB
            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            // Create Email Verification Token Object
            var emailVerificationToken = new EmailVerification
            {
                UserId = user.Id,
                Email = dto.Email,
                Token = hashedToken,
                ExpiresAt = expiresAt,
                IsUsed = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

            // Save Token to DB
            _db.EmailVerifications.Add(emailVerificationToken);
            await _db.SaveChangesAsync();

            _ = Task.Run(async () =>
            {
                try
                {
                    await _emailService.SendVerificationEmailAsync(user.Email, user.FirstName, rawToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send verification email to {Email}", user.Email);
                }
            });

            // Refetch with Role navigation property loaded for token generation
            var createdUser = await _db.Users
                .Include(u => u.Role)
                .FirstAsync(u => u.Id == user.Id);

            // Success Response
            return AuthHelpers.BuildAuthResponse(createdUser, message: "Account created successfully ! A verification email is sent to your inbox.");
        }

        // LOGIN
        public async Task<AuthResponseDTO> LoginAsync(LoginRequestDTO dto)
        {
            // Find user by email — always load Role for token claims
            var user = await _db.Users
                .Include(u => u.Role)
                .Include(u => u.Employee)
                .FirstOrDefaultAsync(u => u.Email == dto.Email.ToLower())
                    ?? throw new KeyNotFoundException("User doesn't exists");

            // Verify user exists and password matches
            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.Password))
                throw new UnauthorizedAccessException("Invalid email or password.");

            // Check account is approved
            if (!user.IsApproved)
                throw new UnauthorizedAccessException("Your account is pending approval.");

            // Check email is verified
            if (user.EmailVerifiedAt == null)
                throw new UnauthorizedAccessException("Please verify your email before logging in.");

            // Revoke all existing refresh tokens for this user
            await _authHelpers.RevokeAllUserRefreshTokensAsync(user.Id);

            // Generate fresh tokens
            var accessToken = _jwtService.GenerateAccessToken(user);
            var refreshToken = await _authHelpers.CreateAndStoreRefreshTokenAsync(user.Id);

            _authHelpers.SetAuthCookies(accessToken, refreshToken);

            return AuthHelpers.BuildAuthResponse(user, accessToken, refreshToken);
        }

        // REFRESH TOKEN
        public async Task<AuthResponseDTO> RefreshTokenAsync()
        {
            var refreshToken = _httpContextAccessor.HttpContext?
                .Request
                .Cookies["refresh_token"];

            if (string.IsNullOrEmpty(refreshToken))
                throw new UnauthorizedAccessException("Refresh token missing.");

            // Find the token in DB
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

            // Revoke the used token
            storedToken.IsRevoked = true;
            storedToken.RevokedAt = DateTime.UtcNow;

            // Issue new tokens
            var newAccessToken = _jwtService.GenerateAccessToken(storedToken.User);
            var newRefreshToken = await _authHelpers.CreateAndStoreRefreshTokenAsync(storedToken.User.Id);

            await _db.SaveChangesAsync();

            _authHelpers.SetAuthCookies(newAccessToken, newRefreshToken);

            return AuthHelpers.BuildAuthResponse(storedToken.User, newAccessToken, newRefreshToken);
        }

        // LOGOUT
        public async Task<object> LogoutAsync(string refreshToken)
        {
            var storedToken = await _db.RefreshTokens
                .FirstOrDefaultAsync(rt => rt.Token == refreshToken);

            // Silently succeed even if token not found — idempotent logout
            if (storedToken == null || storedToken.IsRevoked)
                return new {
                    success = true,
                    message = "Déconnexion avec succès"
                };

            storedToken.IsRevoked = true;
            storedToken.RevokedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // success response
            return new {
                success = true,
                message = "Déconnexion avec succès"
            };
        }

        // Get Me - To return the current authenticated user
        public async Task<object> GetMeAsync(ClaimsPrincipal userClaims)
        {
            var userIdClaim = userClaims.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(userIdClaim))
            {
                return null;
            }

            var user = await _db.Users
                .AsNoTracking()
                .Include(u => u.Role)
                .Include(u => u.Employee)
                .FirstOrDefaultAsync(u => u.Id == int.Parse(userIdClaim));

            if (user is null)
            {
                return null;
            }

            // success response
            return new 
            {
                user.Id,
                user.Email,
                user.FirstName,
                user.LastName,
                Role = new {
                    Id = user.Role.Id,
                    Name = user.Role.Name
                },
                user.IsApproved,
                EmployeeId = user.Employee?.Id
            };
        }

        // GET PROFILE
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

        // VERIFY EMAIL
        public async Task<object> VerifyEmailAsync(string token, string email)
        {
            // Find by email only
            var verificationToken = await _db.EmailVerifications
                .Include(e => e.User)
                .Where(e => e.Email == email && !e.IsUsed && e.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(e => e.CreatedAt)
                .FirstOrDefaultAsync()
                    ?? throw new KeyNotFoundException("Verification link broken or has expired.");

            // verify the raw token against the stored hash
            if (!BCrypt.Net.BCrypt.Verify(token, verificationToken.Token))
                throw new UnauthorizedAccessException("Invalid verification link.");

            // Mark email as verified and token as used
            verificationToken.User.EmailVerifiedAt = DateTime.UtcNow;
            verificationToken.IsUsed = true;
            verificationToken.ExpiresAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Email verified successfully"
            };
        }

        // RESEND EMAIL VERIFICATION
        public async Task<object> ResendEmailVerificationAsync(string Email)
        {
            // Find user by email
            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.Email == Email.ToLower())
                    ?? throw new KeyNotFoundException("User not found.");

            // Already verified — no need to resend
            if (user.EmailVerifiedAt != null)
                throw new InvalidOperationException("Email is already verified.");

            // Expire all previous unused tokens for this user
            var existingTokens = await _db.EmailVerifications
                .Where(e => e.UserId == user.Id && !e.IsUsed && e.ExpiresAt > DateTime.UtcNow)
                .ToListAsync();

            foreach (var t in existingTokens)
                t.ExpiresAt = DateTime.UtcNow;

            // Generate a fresh token
            var (rawToken, hashedToken, expiresAt) = await _authHelpers.GenerateVerificationToken();

            var newVerification = new EmailVerification
            {
                UserId = user.Id,
                Email = user.Email,
                Token = hashedToken,
                ExpiresAt = expiresAt,
                IsUsed = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

            _db.EmailVerifications.Add(newVerification);
            await _db.SaveChangesAsync();

            // Send the email
            _ = Task.Run(async () =>
            {
                try
                {
                    await _emailService.SendVerificationEmailAsync(user.Email, user.FirstName, rawToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to resend verification email to {Email}", user.Email);
                }
            });

            return new
            {
                success = true,
                message = "Verification email resent. Please check your inbox."
            };
        }

        // REQUEST PASSWORD RESET
        public async Task<object> RequestPasswordResetAsync(string email)
        {
            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.Email == email.ToLower());

            // Silently return if user not found to prevent email enumeration
            if (user == null) return new {
                message = "A reset password email is sent to your inbox. Please check it out"
            };

            // Revoke all previous reset tokens
            var oldTokens = await _db.PasswordResets
                .Where(r => r.Email == email.ToLower() && !r.IsUsed)
                .ToListAsync();

            foreach (var token in oldTokens)
            {
                token.IsUsed = true;
                token.UpdatedAt = DateTime.UtcNow;
                token.ExpiresAt = DateTime.UtcNow;
            }

            // Generate a short-lived and single-use reset token
            var resetToken = Convert.ToBase64String(
                System.Security.Cryptography.RandomNumberGenerator.GetBytes(64)
            );

            // Store hashed version of the token — never store raw reset tokens
            var hashedResetToken = BCrypt.Net.BCrypt.HashPassword(resetToken);

            var passwordReset = new PasswordReset {
                UserId = user.Id,
                Email = email,
                ResetToken = hashedResetToken,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

            _db.PasswordResets.Add(passwordReset);
            await _db.SaveChangesAsync();

            _ = Task.Run(async () =>
            {
                try
                {
                    await _emailService.SendPasswordResetEmailAsync(user.Email, user.FirstName, resetToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send verification email to {Email}", user.Email);
                }
            });

            // success response
            return new
            {
                success = true,
                message = "A reset password email is sent to your inbox. Please check it out"
            };
        }

        // Reset Password Method
        public async Task<object> ResetPasswordAsync(string token, string email, ResetPasswordRequestDTO dto)
        {
            // Verify password confirmation
            if (dto.NewPassword != dto.ConfirmPassword)
                throw new InvalidOperationException("Passwords do not match.");

            var resetPasswordToken = await _db.PasswordResets
                .Include(e => e.User)
                .Where(e => e.Email == email && !e.IsUsed && e.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(e => e.CreatedAt)
                .FirstOrDefaultAsync()
                    ?? throw new KeyNotFoundException("Reset link is corrupted or has expired");

            // Verify the raw token against the stored hash
            if (!BCrypt.Net.BCrypt.Verify(token, resetPasswordToken.ResetToken))
                throw new InvalidOperationException("Invalid reset token.");

            // Update password and clear reset token fields
            resetPasswordToken.User.Password = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            resetPasswordToken.IsUsed = true;

            // Revoke all refresh tokens — forces re-login on all devices
            await _authHelpers.RevokeAllUserRefreshTokensAsync(resetPasswordToken.User.Id);

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Password reset successfully"
            };
        }

        // Verify the Reset Password Token validity
        public async Task<object> VerifyResetTokenAsync(string token, string email)
        {
            var resetPasswordToken = await _db.PasswordResets
                .Where(e => e.Email == email && !e.IsUsed && e.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(e => e.CreatedAt)
                .FirstOrDefaultAsync()
                    ?? throw new KeyNotFoundException("Reset link is corrupted or has expired");

            if (!BCrypt.Net.BCrypt.Verify(token, resetPasswordToken.ResetToken))
                throw new KeyNotFoundException("Reset link is corrupted or has expired");

            // success response
            return new
            {
                success = true,
                message = "Link is valid"
            };
        }
    }
}
