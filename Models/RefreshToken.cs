using ERP_Platform_API.Entities;

namespace ERP_Platform_API.Models
{
    public class RefreshToken : BaseEntity
    {
        public int Id { get; set; }
        public int UserId { get; set; } // FK
        public required string Token { get; set; }
        public DateTime ExpiresAt { get; set; }
        public bool IsRevoked { get; set; } = false;
        public DateTime? RevokedAt { get; set; }

        // Navigation Property
        public User User { get; set; } = null!;
    }
}