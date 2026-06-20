using ERP_Platform_API.Application.DTOs.HR.Payroll;

namespace ERP_Platform_API.Application.Interfaces.Payroll
{
    public interface IIrppCalculator
    {
        decimal CalculateMonthly(decimal taxableMonthly, decimal annualDeductions, Dictionary<string, PayrollRuleResponseDTO> activeRules);
    }
}