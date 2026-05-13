using ERP_Platform_API.Application.Enums.Finance;

namespace ERP_Platform_API.Domain.Entities.Finance
{
    public class Account : BaseEntity
    {
        public int Id { get; set; }
        public int AccountPlanId { get; set; }
        public required string Code { get; set; } // example "411000"
        public required string Label { get; set; } // example "Clients"
        public AccountClass Class { get; set; } // 1 - 7
        public AccountType Type { get; set; } // Asset, Liability, Equity, Revenue, Expense
        public AccountNature Nature { get; set; } // debit or credit
        public bool IsLeaf { get; set; } = true; // false = parent/group account
        public bool IsActive { get; set; } = true;

        // Self-referencing hierarchy
        public int? ParentId { get; set; }
        public Account? Parent { get; set; }
        public ICollection<Account> Children { get; set; } = [];

        // Navigation
        public AccountPlan AccountPlan { get; set; } = null!;
        public ICollection<JournalEntryLine> JournalEntryLines { get; set; } = [];
        public ICollection<BudgetLine> BudgetLines { get; set; } = [];
    }
}