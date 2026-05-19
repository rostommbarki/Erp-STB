using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Application.Interfaces.Payroll;
using ERP_Platform_API.Domain.Entities.HR;

namespace ERP_Platform_API.Infrastructure.Helpers
{
    public class FamilyDeductionCalculator : IFamilyDeductionCalculator
    {
        public decimal CalculateAnnualDeduction(Employee employee)
        {
            decimal deduction = 0;

            // Chef de famille
            if (employee.IsHeadOfFamily)
                deduction += 300m;

            var children = employee.Child
                .Where(c => c.InCharge)
                .Take(4)
                .ToList();

            for (int i = 0; i < children.Count; i++)
            {
                deduction += i switch
                {
                    0 => 100m,
                    1 => 100m,
                    2 => 200m,
                    3 => 1000m,
                    _ => 0
                };

                if (children[i].Type == ChildType.Handicape) {
                    deduction += 1000m;
                }
            }

            return deduction;
        }
    }
}