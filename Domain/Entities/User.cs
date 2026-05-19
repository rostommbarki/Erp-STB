using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Domain.Entities.HR;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Domain.Entities
{
    [Index(nameof(Email), IsUnique = true)]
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

        // Navigation — optional, not every user is an employee
        public Role Role { get; set; } = null!;
        public Employee? Employee { get; set; }
        public ICollection<EmailVerification> EmailVerifications { get; set; } = [];
        public ICollection<PasswordReset> PasswordResets { get; set; } = [];
    }
}
