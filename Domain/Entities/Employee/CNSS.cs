using ERP_Platform_API.Domain.Entities.HR;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Domain.Entities
{
    [Index (nameof(EmployeeId), IsUnique = true)]
    [Index (nameof(SocialSecurityNumber), IsUnique = true)]
    [Index (nameof(EmployerRegistrationNumber), IsUnique = true)]
    public class CNSS : BaseEntity
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public string SocialSecurityNumber { get; set; } = null!;
        public string? EmployerRegistrationNumber { get; set; } = null!;

        // Navigation properties
        public Employee Employee { get; set; } = null!;
    }
}