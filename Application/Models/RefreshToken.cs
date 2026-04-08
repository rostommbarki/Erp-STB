using ERP_Platform_API.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Application.Models
{
    [Index (nameof(Id), IsUnique = true)]
    [Index(nameof(Token), IsUnique = true)]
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