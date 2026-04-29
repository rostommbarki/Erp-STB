using ERP_Platform_API.Application.Interfaces.Payroll;

namespace ERP_Platform_API.Infrastructure.Helpers
{
    public class CnssCalculator : ICnssCalculator
    {
        private const decimal EmployeeRate = 0.0968m; // 9.68%
        private const decimal EmployerRate = 0.1657m; // 16.57%
        
        private const decimal CnssCeiling = 6000m;

        public (decimal employee, decimal employer) Calculate(decimal grossSalary)
        {
            var baseSalary = Math.Min(grossSalary, CnssCeiling);

            var employee = Math.Round(baseSalary * EmployeeRate, 3);
            var employer = Math.Round(baseSalary * EmployerRate, 3);

            return (employee, employer);
        }
    }
}