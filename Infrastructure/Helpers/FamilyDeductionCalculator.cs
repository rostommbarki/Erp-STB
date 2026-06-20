using ERP_Platform_API.Application.DTOs.HR.Payroll;
using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Application.Interfaces.Payroll;
using ERP_Platform_API.Domain.Entities.HR;

namespace ERP_Platform_API.Infrastructure.Helpers
{
    public class FamilyDeductionCalculator : IFamilyDeductionCalculator
    {
        public decimal CalculateAnnualDeduction(Employee employee, Dictionary<string, PayrollRuleResponseDTO> activeRules)
        {
            decimal deduction = 0;

            // Chef de famille
            if (employee.IsHeadOfFamily)
                deduction += activeRules.ContainsKey("FAMILY_HEAD") ? activeRules["FAMILY_HEAD"].Value : 300m;

            var children = employee.Child
                .Where(c => c.InCharge)
                .Take(4)
                .ToList();

            for (int i = 0; i < children.Count; i++)
            {
                var child = children[i];
                decimal childValue = 0m;

                switch (child.Type)
                {
                    case ChildType.Handicape:
                        childValue = activeRules.ContainsKey("FAMILY_HANDICAP") ? activeRules["FAMILY_HANDICAP"].Value : 2000m;
                        break;
                    case ChildType.Etudiant:
                        childValue = activeRules.ContainsKey("FAMILY_STUDENT") ? activeRules["FAMILY_STUDENT"].Value : 1000m;
                        break;
                    case ChildType.Boursier:
                        // Boursiers n'ont généralement pas droit à la déduction fiscale car pris en charge par l'état
                        childValue = 0m; 
                        break;
                    default:
                        // Enfant normal (Type 0) ou non spécifié
                        childValue = activeRules.ContainsKey("FAMILY_CHILD_BASE") ? activeRules["FAMILY_CHILD_BASE"].Value : 300m;
                        break;
                }

                deduction += childValue;
            }

            return deduction;
        }
    }
}