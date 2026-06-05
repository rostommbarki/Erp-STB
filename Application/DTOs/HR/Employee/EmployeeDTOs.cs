using ERP_Platform_API.Application.Enums.HR;

namespace ERP_Platform_API.Application.DTOs.HR.Employee
{
    public class EmployeeCreateDTO
    {
        public int? RoleId { get; set; } // default to Employee
        public string Email { get; set; } = null!;
        public string Password { get; set; } = null!;
        public required string FirstName { get; set; }
        public required string LastName { get; set; }
        public required string CIN { get; set; }
        public DateOnly DateOfBirth { get; set; }
        public Gender Gender { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public bool IsHeadOfFamily { get; set; }
        public DateOnly HireDate { get; set; }
        public ContractType ContractType { get; set; }
        public DateOnly? ContractEndDate { get; set; }
        public decimal BaseSalary { get; set; }
        public string? Category { get; set; }
        public required string PositionTitle { get; set; }
        public int DepartmentId { get; set; }
        public int? AgencyId { get; set; }
        public int? ManagerId { get; set; }
        public bool IsApproved { get; set; } = true;
    }

    public class EmployeeUpdateDTO
    {
        // Account
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public int? RoleId { get; set; }

        // Personal — all were missing
        public string? Cin { get; set; }
        public DateOnly? DateOfBirth { get; set; }
        public Gender? Gender { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public bool? IsHeadOfFamily { get; set; }

        // Employment — HireDate was missing
        public DateTime? HireDate { get; set; }
        public ContractType? ContractType { get; set; }
        public DateOnly? ContractEndDate { get; set; }
        public decimal? BaseSalary { get; set; }
        public string? Category { get; set; }
        public string? PositionTitle { get; set; }

        // Assignment — these are nullable FKs, null = unassign
        public int? DepartmentId { get; set; }
        public int? AgencyId { get; set; }
        public int? ManagerId { get; set; }
    }

    public class EmployeeQueryParams
    {
        private const int MaxPageSize = 50;
        private int _pageSize = 10;

        public int PageNumber { get; set; } = 1;
        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = value > MaxPageSize ? MaxPageSize : value;
        }

        // Full-text search — name, CIN, position, category
        public string? Search { get; set; }

        // Exact filters
        public int?          DepartmentId  { get; set; }
        public int?          AgencyId      { get; set; }
        public int?          ManagerId     { get; set; }
        public Gender?       Gender        { get; set; }
        public ContractType? ContractType  { get; set; }

        // Sorting
        public string? OrderBy { get; set; } = "lastName";
        public bool    Desc    { get; set; } = false;
    }

    public class EmployeePersonalUpdateDTO
    {
        public string? Phone { get; set; }
        public string? Address { get; set; }
    }

    public class EmployeeResponseDTO
    {
        public int Id { get; set; }
        public int? UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string CIN { get; set; } = string.Empty;
        public DateOnly? DateOfBirth { get; set; }
        public string Gender { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? PhotoUrl { get; set; }
        public DateOnly HireDate { get; set; }
        public string ContractType { get; set; } = string.Empty;
        public DateOnly? ContractEndDate { get; set; }
        public decimal BaseSalary { get; set; }
        public string? Category { get; set; }
        public string PositionTitle { get; set; } = string.Empty;
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int? AgencyId { get; set; }
        public string? AgencyName { get; set; }
        public int? ManagerId { get; set; }
        public string? ManagerName { get; set; }
        public bool? IsApproved { get; set; }
        public bool IsHeadOfFamily { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class OrgChartNodeDTO
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string PositionTitle { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string? PhotoUrl { get; set; }
        public int? ManagerId { get; set; }
        public List<OrgChartNodeDTO> Subordinates { get; set; } = [];
    }

    public class EmployeeHistoryResponseDTO
    {
        public int Id { get; set; }
        public string ChangeType { get; set; } = string.Empty;
        public string? PreviousValue { get; set; }
        public string? NewValue { get; set; }
        public DateTime EffectiveDate { get; set; }
        public string? Note { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
