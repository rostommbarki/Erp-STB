using ERP_Platform_API.Domain.Entities;

namespace ERP_Platform_API.Application.Interfaces.Payroll
{
    public interface IFamilyDeductionCalculator
    {
        decimal CalculateAnnualDeduction(User employee);
    }
}