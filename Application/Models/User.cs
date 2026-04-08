using ERP_Platform_API.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Application.Models
{
    [Index (nameof(Id), IsUnique = true)]
    public class User : BaseEntity
    {
        public int Id { get; set; }
        public required string FirstName { get; set; }
        public required string LastName { get; set; }
        public required string Email { get; set; }
        public required string Password { get; set; }
        public int RoleId { get; set; }
        public bool IsApproved { get; set; } = false;
        public DateTime? EmailVerifiedAt { get; set; } = null;

        // Navigation Property
        public Role Role { get; set; } = null!;
        public ICollection<EmailVerification> EmailVerifications { get; set; } = null!;
        public ICollection<PasswordReset> PasswordResets { get; set; } = null!;
    }
}
