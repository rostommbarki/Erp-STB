namespace ERP_Platform_API.Domain.Entities.Finance
{
    public class AccountMatching : BaseEntity
    {
        public int Id { get; set; }
        public int AccountId { get; set; }
        public required string MatchingCode { get; set; } // example "A001" - auto-generated
        public DateTime MatchedAt { get; set; }
        public int MatchedByUserId { get; set; }
        public bool IsReversed { get; set; } = false; // can be unlettered

        // Navigation
        public Account Account { get; set; } = null!;
        public User MatchedBy { get; set; } = null!;
        public ICollection<JournalEntryLine> Lines { get; set; } = [];
    }
}