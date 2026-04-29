using ERP_Platform_API.Application.Interfaces.Payroll;

namespace ERP_Platform_API.Infrastructure.Helpers
{
    public class IrppCalculator : IIrppCalculator
    {
        public decimal CalculateMonthly(decimal taxableMonthly, decimal annualDeductions)
        {
            var annualIncome = (taxableMonthly * 12) - annualDeductions;

            if (annualIncome < 0)
                annualIncome = 0;

            decimal annualTax = 0;

            if (annualIncome <= 5000)
                annualTax = 0;
            else if (annualIncome <= 20000)
                annualTax = (annualIncome - 5000) * 0.15m;
            else if (annualIncome <= 30000)
                annualTax = (15000 * 0.15m) +
                            ((annualIncome - 20000) * 0.25m);
            else if (annualIncome <= 50000)
                annualTax = (15000 * 0.15m) +
                            (10000 * 0.25m) +
                            ((annualIncome - 30000) * 0.30m);
            else
                annualTax = (15000 * 0.15m) +
                            (10000 * 0.25m) +
                            (20000 * 0.30m) +
                            ((annualIncome - 50000) * 0.35m);

            return Math.Round(annualTax / 12, 3);
        }
    }
}