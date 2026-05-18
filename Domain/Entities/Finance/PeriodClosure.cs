using ERP_Platform_API.Application.Enums.Finance;

namespace ERP_Platform_API.Domain.Entities.Finance
{
    public class PeriodClosure : BaseEntity
    {
        public int Id { get; set; }
        public int Month { get; set; } // 1–12, or 0 for annual
        public int Year { get; set; }
        public ClosureType Type { get; set; } // Monthly, Annual
        public ClosureStatus Status { get; set; } = ClosureStatus.InProgress;
        public DateTime? ClosedAt { get; set; }
        public int? ClosedByUserId { get; set; }
        public User? ClosedBy { get; set; }
        public string? ReopenReason { get; set; }
        public int? ReopenedByUserId { get; set; }
        public User? ReopenedBy { get; set; }
        public DateTime? ReopenedAt { get; set; }

        // Navigation
        public ICollection<ClosureChecklistItem> ChecklistItems { get; set; } = [];
    }
}