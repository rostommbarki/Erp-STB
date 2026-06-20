using ERP_Platform_API.Application.DTOs.HR.Payroll;
using ERP_Platform_API.Domain.Entities.HR;

namespace ERP_Platform_API.Application.Interfaces.Payroll
{
    public interface IFamilyDeductionCalculator
    {
        decimal CalculateAnnualDeduction(Employee employee, Dictionary<string, PayrollRuleResponseDTO> activeRules);
    }
}