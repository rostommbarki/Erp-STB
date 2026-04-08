using ERP_Platform_API.Domain.Entities;

namespace ERP_Platform_API.Application.Models
{
    public class EmailVerification : BaseEntity
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Email { get; set; } = null!;
        public string Token { get; set; } = null!;
        public DateTime ExpiresAt { get; set; }
        public bool IsUsed { get; set; } = false;

        // Navigation Properties
        public User User { get; set; } = null!;

    }
}
