namespace ERP_Platform_API.Domain.Entities.HR
{
    public class LeaveType : BaseEntity
    {
        public int Id { get; set; }
        public required string Name { get; set; }  // e.g. "Annuel", "Maladie", "Exceptionnel"
        public int AnnualAllowanceDays { get; set; }
        public bool IsCarryForward { get; set; } = false;
        public bool RequiresJustification { get; set; } = false;

        // Navigation
        public ICollection<LeaveBalance> Balances { get; set; } = [];
        public ICollection<LeaveRequest> Requests { get; set; } = [];
    }
}
