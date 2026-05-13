namespace ERP_Platform_API.Domain.Entities.Finance
{
    public class BudgetLine : BaseEntity
    {
        public int Id { get; set; }
        public int BudgetId { get; set; }
        public int AccountId { get; set; }
        public decimal AllocatedAmount { get; set; }
        public decimal ConsumedAmount { get; set; } = 0; // updated on each journal entry

        // Computed — not stored, calculated on read
        public decimal RemainingAmount => AllocatedAmount - ConsumedAmount;
        public decimal ConsumptionRate => AllocatedAmount == 0
            ? 0
            : Math.Round(ConsumedAmount / AllocatedAmount * 100, 2);

        // Navigation
        public Budget Budget { get; set; } = null!;
        public Account Account { get; set; } = null!;
    }
}