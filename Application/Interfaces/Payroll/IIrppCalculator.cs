namespace ERP_Platform_API.Application.Interfaces.Payroll
{
    public interface IIrppCalculator
    {
        decimal CalculateMonthly(decimal taxableMonthly, decimal annualDeductions);
    }
}