using ERP_Platform_API.Application.Enums.Finance;

namespace ERP_Platform_API.Application.DTOs.Finance
{
    public class CreateAccountPlanDTO
    {
        public required string Name { get; set; }
        public AccountingStandard Standard { get; set; }
        public bool? IsActive { get; set; }
    }

    public class UpdateAccountPlanDTO
    {
        public string? Name { get; set; }
        public AccountingStandard? Standard { get; set; }
        public bool? IsActive { get; set; }
    }
}