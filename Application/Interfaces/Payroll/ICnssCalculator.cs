using ERP_Platform_API.Application.DTOs.HR.Payroll;

namespace ERP_Platform_API.Application.Interfaces.Payroll
{
    public interface ICnssCalculator
    {
        (decimal employee, decimal employer) Calculate(decimal grossSalary, Dictionary<string, PayrollRuleResponseDTO> activeRules);
    }
}