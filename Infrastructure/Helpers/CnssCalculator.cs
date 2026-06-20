using ERP_Platform_API.Application.DTOs.HR.Payroll;
using ERP_Platform_API.Application.Interfaces.Payroll;

namespace ERP_Platform_API.Infrastructure.Helpers
{
    public class CnssCalculator : ICnssCalculator
    {
        public (decimal employee, decimal employer) Calculate(decimal grossSalary, Dictionary<string, PayrollRuleResponseDTO> activeRules)
        {
            var employeeRate = activeRules.ContainsKey("CNSS_EMPLOYEE") ? activeRules["CNSS_EMPLOYEE"].Value : 0.0918m;
            var employerRate = activeRules.ContainsKey("CNSS_EMPLOYER") ? activeRules["CNSS_EMPLOYER"].Value : 0.1657m;
            
            // Assume 6000 ceiling if not specified, wait, the ceiling is part of the CNSS_EMPLOYEE rule!
            var cnssCeiling = activeRules.ContainsKey("CNSS_EMPLOYEE") && activeRules["CNSS_EMPLOYEE"].Ceiling.HasValue 
                ? activeRules["CNSS_EMPLOYEE"].Ceiling.Value 
                : 6000m;

            var baseSalary = Math.Min(grossSalary, cnssCeiling);

            var employee = Math.Round(baseSalary * employeeRate, 3);
            var employer = Math.Round(baseSalary * employerRate, 3);

            return (employee, employer);
        }
    }
}