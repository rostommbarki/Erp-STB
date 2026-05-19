using ERP_Platform_API.Application.Enums.HR;

namespace ERP_Platform_API.Domain.Entities.HR
{
    public class EmployeeHistory : BaseEntity
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public EmployeeHistoryType ChangeType { get; set; }
        public string? PreviousValue { get; set; }
        public string? NewValue { get; set; }
        public DateTime EffectiveDate { get; set; }
        public string? Note { get; set; }

        // Navigation
        public Employee Employee { get; set; } = null!;
    }
}
