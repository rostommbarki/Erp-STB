using ERP_Platform_API.Application.Enums.Finance;

namespace ERP_Platform_API.Domain.Entities.Finance
{
    public class BudgetAlert : BaseEntity
    {
        public int Id { get; set; }
        public int BudgetId { get; set; }
        public BudgetAlertPercentage Percentage { get; set; } // 80%, 95%, 100%
        public DateTime TriggeredAt { get; set; }
        public bool IsAcknowledged { get; set; } = false;

        // Navigation
        public Budget Budget { get; set; } = null!;
    }
}