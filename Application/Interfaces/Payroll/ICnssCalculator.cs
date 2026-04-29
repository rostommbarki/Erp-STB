namespace ERP_Platform_API.Application.Interfaces.Payroll
{
    public interface ICnssCalculator
    {
        (decimal employee, decimal employer) Calculate(decimal grossSalary);
    }
}