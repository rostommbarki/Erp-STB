using ERP_Platform_API.Application.DTOs.HR.Payroll;
using ERP_Platform_API.Application.Interfaces.Payroll;

namespace ERP_Platform_API.Infrastructure.Helpers
{
    public class IrppCalculator : IIrppCalculator
    {
        public decimal CalculateMonthly(decimal taxableMonthly, decimal annualDeductions, Dictionary<string, PayrollRuleResponseDTO> activeRules)
        {
            var annualIncome = (taxableMonthly * 12) - annualDeductions;

            if (annualIncome <= 0)
                return 0;

            // Get all IRPP rules
            var irppRules = activeRules.Values
                .Where(r => r.Category == "Irpp")
                .OrderBy(r => r.MinThreshold ?? 0)
                .ToList();

            // Fallback to hardcoded if no rules configured
            if (!irppRules.Any())
            {
                return CalculateLegacyIrpp(annualIncome);
            }

            decimal annualTax = 0;
            decimal remainingIncome = annualIncome;

            foreach (var tranche in irppRules)
            {
                var min = tranche.MinThreshold ?? 0;
                var max = tranche.MaxThreshold;

                if (annualIncome <= min)
                    break; // Income doesn't reach this tranche

                var taxableInThisTranche = 0m;

                if (max.HasValue)
                {
                    if (annualIncome >= max.Value)
                        taxableInThisTranche = max.Value - min;
                    else
                        taxableInThisTranche = annualIncome - min;
                }
                else
                {
                    // No max limit (last tranche)
                    taxableInThisTranche = annualIncome - min;
                }

                annualTax += taxableInThisTranche * tranche.Value;
            }

            return Math.Round(annualTax / 12, 3);
        }

        private decimal CalculateLegacyIrpp(decimal annualIncome)
        {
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