using ERP_Platform_API.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Application.Models
{
    [Index (nameof(Id), IsUnique = true)]
    [Index (nameof(ResetToken), IsUnique = true)]
    public class PasswordReset : BaseEntity
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Email { get; set; } = null!;
        public string ResetToken { get; set; } = null!;
        public DateTime ExpiresAt { get; set; }
        public bool IsUsed { get; set; } = false;

        // Navigation Properties
        public User User { get; set; } = null!;
    }
}
