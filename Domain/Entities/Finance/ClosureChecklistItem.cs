namespace ERP_Platform_API.Domain.Entities.Finance
{
    public class ClosureChecklistItem : BaseEntity
    {
        public int Id { get; set; }
        public int PeriodClosureId { get; set; }
        public required string StepName { get; set; }
        public int Order { get; set; }
        public bool IsCompleted { get; set; } = false;
        public DateTime? CompletedAt { get; set; }
        public int? CompletedByUserId { get; set; }
        public User? CompletedBy { get; set; }

        // Navigation
        public PeriodClosure PeriodClosure { get; set; } = null!;
    }
}