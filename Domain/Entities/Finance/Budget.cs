using ERP_Platform_API.Domain.Entities.HR;

namespace ERP_Platform_API.Domain.Entities.Finance
{
    public class Budget : BaseEntity
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public int FiscalYear { get; set; } // example 2025

        // if the Budget is for a Department 
        public int? DepartmentId { get; set; }
        public Department? Department { get; set; }

        // if the Budget is for a Agency 
        public int? AgencyId { get; set; }
        public Agency? Agency { get; set; }

        public string? CostCenter { get; set; }
        public decimal TotalAmount { get; set; }
        public bool IsApproved { get; set; } = false;

        // Navigation
        public ICollection<BudgetLine> Lines { get; set; } = [];
        public ICollection<BudgetAlert> Alerts { get; set; } = [];
    }
}