namespace ERP_Platform_API.Domain.Entities.HR
{
    public class LeaveBalance : BaseEntity
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int LeaveTypeId { get; set; }
        public int Year { get; set; }
        public decimal AllocatedDays { get; set; }
        public decimal UsedDays { get; set; }
        public decimal PendingDays { get; set; }

        public decimal RemainingDays => AllocatedDays - UsedDays - PendingDays;

        // Navigation
        public User User { get; set; } = null!;
        public LeaveType LeaveType { get; set; } = null!;
    }
}
