namespace ERP_Platform_API.Application.DTOs.Finance
{
    // Budget
    public class CreateBudgetDTO
    {
        public string Name { get; set; } = string.Empty;
        public int FiscalYear { get; set; }
        public int? DepartmentId { get; set; }
        public int? AgencyId { get; set; }
        public string? CostCenter { get; set; }
        public decimal TotalAmount { get; set; }
        public List<CreateBudgetLineDTO> Lines { get; set; } = [];
    }

    public class UpdateBudgetDTO
    {
        public string? Name { get; set; }
        public int? DepartmentId { get; set; }
        public int? AgencyId { get; set; }
        public string? CostCenter { get; set; }
        public decimal? TotalAmount { get; set; }
    }

    // Budget Lines
    public class CreateBudgetLineDTO
    {
        public int AccountId { get; set; }
        public decimal AllocatedAmount { get; set; }
    }

    public class UpdateBudgetLineDTO
    {
        public decimal AllocatedAmount { get; set; }
    }

    // Filters
    public class BudgetFilterDTO
    {
        public int? FiscalYear { get; set; }
        public int? DepartmentId { get; set; }
        public int? AgencyId { get; set; }
        public bool? IsApproved { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}