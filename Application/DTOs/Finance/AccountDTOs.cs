using ERP_Platform_API.Application.Enums.Finance;

namespace ERP_Platform_API.Application.DTOs.Finance
{
    public class CreateAccountDTO
    {
        public int AccountPlanId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public AccountClass Class { get; set; }
        public AccountType Type { get; set; }
        public AccountNature Nature { get; set; }
        public int? ParentId { get; set; }
        public bool? IsActive { get; set; }
    }

    // Update Account DTO
    public class UpdateAccountDTO
    {
        public string? Code { get; set; }
        public string? Label { get; set; }
        public AccountClass? Class { get; set; }
        public AccountType? Type { get; set; }
        public AccountNature? Nature { get; set; }
        public int? ParentId { get; set; }
        public bool? IsActive { get; set; }
    }

    // Used internally for flat list and tree building
    public class AccountFlatDTO
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Class { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Nature { get; set; } = string.Empty;
        public int? ParentId { get; set; }
        public bool IsLeaf { get; set; }
        public bool IsActive { get; set; }
    }

    public class AccountTreeDTO
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Class { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Nature { get; set; } = string.Empty;
        public bool IsLeaf { get; set; }
        public bool IsActive { get; set; }
        public List<AccountTreeDTO> Children { get; set; } = [];
    }

    public class AccountResponseDTO
    {
        public int Id { get; set; }
        public int AccountPlanId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Class { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Nature { get; set; } = string.Empty;
        public bool IsLeaf { get; set; }
        public bool IsActive { get; set; }
        public int? ParentId { get; set; }
        public string? ParentCode { get; set; }
        public List<AccountResponseDTO> Children { get; set; } = [];
        public decimal Balance { get; set; } // computed from journal entries
    }
}