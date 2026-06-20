using ERP_Platform_API.Application.Enums.HR;

namespace ERP_Platform_API.Application.DTOs.HR.Salary
{
    // ═══════════════════════════════════════════════════════════════════════
    //  SALARY STRUCTURE DTOs
    // ═══════════════════════════════════════════════════════════════════════

    public class SalaryStructureCreateDTO
    {
        public required string Name { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class SalaryStructureUpdateDTO
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public bool? IsActive { get; set; }
    }

    public class SalaryStructureResponseDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public int ComponentsCount { get; set; }
        public int ContractsCount { get; set; }
        public List<SalaryComponentResponseDTO> Components { get; set; } = [];
        public DateTime CreatedAt { get; set; }
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  SALARY COMPONENT DTOs
    // ═══════════════════════════════════════════════════════════════════════

    public class SalaryComponentCreateDTO
    {
        public required string Name { get; set; }
        public SalaryComponentType Type { get; set; }
        public SalaryComponentCategory Category { get; set; }
        public CalculationMethod Method { get; set; }
        public decimal Amount { get; set; }
        public bool IsTaxable { get; set; } = true;
        public bool IsSubjectToCnss { get; set; } = true;
        public int DisplayOrder { get; set; } = 0;
    }

    public class SalaryComponentUpdateDTO
    {
        public string? Name { get; set; }
        public SalaryComponentType? Type { get; set; }
        public SalaryComponentCategory? Category { get; set; }
        public CalculationMethod? Method { get; set; }
        public decimal? Amount { get; set; }
        public bool? IsTaxable { get; set; }
        public bool? IsSubjectToCnss { get; set; }
        public int? DisplayOrder { get; set; }
    }

    public class SalaryComponentResponseDTO
    {
        public int Id { get; set; }
        public int SalaryStructureId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Method { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public bool IsTaxable { get; set; }
        public bool IsSubjectToCnss { get; set; }
        public int DisplayOrder { get; set; }
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  SIMULATION DTO
    // ═══════════════════════════════════════════════════════════════════════

    public class SalarySimulationResponseDTO
    {
        public decimal BaseSalary { get; set; }
        public decimal TotalEarnings { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal GrossSalary { get; set; }
        public decimal EstimatedCnss { get; set; }
        public decimal EstimatedTaxable { get; set; }
        public decimal EstimatedIrpp { get; set; }
        public decimal EstimatedNetSalary { get; set; }
        public List<CalculatedComponentDTO> CalculatedComponents { get; set; } = [];
    }

    public class CalculatedComponentDTO
    {
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;    // Earning / Deduction
        public decimal CalculatedAmount { get; set; }
        public bool IsTaxable { get; set; }
        public bool IsSubjectToCnss { get; set; }
    }
}
