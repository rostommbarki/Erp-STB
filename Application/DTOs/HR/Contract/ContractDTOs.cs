using ERP_Platform_API.Application.Enums.HR;

namespace ERP_Platform_API.Application.DTOs.HR.Contract
{
    // ═══════════════════════════════════════════════════════════════════════
    //  CONTRACT DTOs
    // ═══════════════════════════════════════════════════════════════════════

    public class ContractCreateDTO
    {
        public int EmployeeId { get; set; }
        public ContractType Type { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public int? TrialPeriodMonths { get; set; }
        public decimal BaseSalary { get; set; }
        public string? WorkSchedule { get; set; }
        public string? Notes { get; set; }
    }

    public class ContractUpdateDTO
    {
        public DateOnly? EndDate { get; set; }
        public string? WorkSchedule { get; set; }
        public string? Notes { get; set; }
    }

    public class ContractRenewDTO
    {
        public ContractType NewType { get; set; }
        public DateOnly NewStartDate { get; set; }
        public DateOnly? NewEndDate { get; set; }
        public int? TrialPeriodMonths { get; set; }
        public decimal NewBaseSalary { get; set; }
        public string? WorkSchedule { get; set; }
        public string? Notes { get; set; }
    }

    public class ContractFilterDTO
    {
        private const int MaxPageSize = 50;
        private int _pageSize = 10;

        public int PageNumber { get; set; } = 1;
        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = value > MaxPageSize ? MaxPageSize : value;
        }
        public int? EmployeeId { get; set; }
        public ContractStatus? Status { get; set; }
        public ContractType? Type { get; set; }
    }

    public class ContractResponseDTO
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public int? TrialPeriodMonths { get; set; }
        public DateOnly? TrialEndDate { get; set; }
        public decimal BaseSalary { get; set; }
        public string? WorkSchedule { get; set; }
        public string? Notes { get; set; }
        public string? DocumentUrl { get; set; }
        public int? PreviousContractId { get; set; }
        public int AmendmentCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  AMENDMENT DTOs
    // ═══════════════════════════════════════════════════════════════════════

    public class AmendmentCreateDTO
    {
        public required string Description { get; set; }
        public AmendmentType Type { get; set; }
        public string? PreviousValue { get; set; }
        public string? NewValue { get; set; }
        public DateOnly EffectiveDate { get; set; }
    }

    public class AmendmentResponseDTO
    {
        public int Id { get; set; }
        public int ContractId { get; set; }
        public string Reference { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string? PreviousValue { get; set; }
        public string? NewValue { get; set; }
        public DateOnly EffectiveDate { get; set; }
        public string? DocumentUrl { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  EXPIRING CONTRACT ALERT DTO
    // ═══════════════════════════════════════════════════════════════════════

    public class ExpiringContractDTO
    {
        public int ContractId { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public string ContractType { get; set; } = string.Empty;
        public DateOnly EndDate { get; set; }
        public int DaysRemaining { get; set; }
    }
}
