using ERP_Platform_API.Application.Enums.Finance;

namespace ERP_Platform_API.Domain.Entities.Finance
{
    public class AccountPlan : BaseEntity
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public AccountingStandard Standard { get; set; }
        public bool IsActive { get; set; } = true;

        // Navigation
        public ICollection<Account> Accounts { get; set; } = [];
    }
}