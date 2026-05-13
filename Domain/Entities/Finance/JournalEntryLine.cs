namespace ERP_Platform_API.Domain.Entities.Finance
{
    public class JournalEntryLine : BaseEntity
    {
        public int Id { get; set; }
        public int JournalEntryId { get; set; }
        public int AccountId { get; set; }
        public decimal Debit { get; set; } = 0;
        public decimal Credit { get; set; } = 0;
        public string? Description { get; set; }

        // links matching debit/credit lines for the same account
        public int? MatchingId { get; set; }
        public AccountMatching? Matching { get; set; }

        // Navigation
        public JournalEntry JournalEntry { get; set; } = null!;
        public Account Account { get; set; } = null!;
    }
}