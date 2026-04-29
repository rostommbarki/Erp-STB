using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Domain.Entities
{
    [Index (nameof(UserId), IsUnique = true)]
    [Index (nameof(SocialSecurityNumber), IsUnique = true)]
    [Index (nameof(EmployerRegistrationNumber), IsUnique = true)]
    public class CNSS : BaseEntity
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string SocialSecurityNumber { get; set; } = null!;
        public string? EmployerRegistrationNumber { get; set; } = null!;

        // Navigation properties
        public User User { get; set; } = null!;
    }
}