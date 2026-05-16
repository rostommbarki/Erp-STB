using ERP_Platform_API.Application.Enums.Finance;

namespace ERP_Platform_API.Domain.Entities.Finance
{
    public class JournalEntry : BaseEntity
    {
        public int Id { get; set; }
        public required string Reference { get; set; } // example "JNL-2025-00042"
        public required string Description { get; set; }
        public DateTime EntryDate { get; set; }
        public JournalEntryStatus Status { get; set; } = JournalEntryStatus.Draft;
        public JournalType JournalType { get; set; } = JournalType.OD;

        public int CreatedByUserId { get; set; }
        public int? PostedByUserId { get; set; }
        public User? PostedBy { get; set; } = null!;
        public DateTime? PostedAt { get; set; }

        // Period lock — entry cannot be modified after closure
        public bool IsLocked { get; set; } = false;

        // Navigation
        public ICollection<JournalEntryLine> Lines { get; set; } = [];
    }
}