using ERP_Platform_API.Application.Enums.HR;

namespace ERP_Platform_API.Domain.Entities.HR
{
    public class LeaveRequest : BaseEntity
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public int LeaveTypeId { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public decimal TotalDays { get; set; }   // working days only
        public string? Reason { get; set; }
        public string? JustificationFilePath { get; set; }

        // Workflow
        public LeaveStatus Status { get; set; } = LeaveStatus.Pending;
        public int? ManagerId { get; set; }
        public int? HRId { get; set; }
        public string? ManagerNote { get; set; }
        public string? HRNote { get; set; }
        public DateTime? ManagerActionAt { get; set; }
        public DateTime? HRActionAt { get; set; }

        // Navigation
        public Employee Employee { get; set; } = null!;
        public LeaveType LeaveType { get; set; } = null!;
        public Employee? Manager { get; set; }
        public Employee? HR { get; set; }
    }
}
