namespace ERP_Platform_API.Domain.Entities.Finance
{
    public class ClosureChecklistItem : BaseEntity
    {
        public int Id { get; set; }
        public int PeriodClosureId { get; set; }
        public required string StepName { get; set; }
        public required string Description { get; set; } // what to check
        public int Order { get; set; }
        public bool IsAutoValidated { get; set; } = false; // system runs it automatically
        public bool IsCompleted { get; set; } = false;
        public bool? AutoValidationPassed { get; set; } // result of auto check
        public string? AutoValidationDetail { get; set; } // details from auto check
        public string? Notes { get; set; } // manual notes by user
        public DateTime? CompletedAt { get; set; }
        public int? CompletedByUserId { get; set; }
        public User? CompletedBy { get; set; }

        // Navigation
        public PeriodClosure PeriodClosure { get; set; } = null!;
    }
}