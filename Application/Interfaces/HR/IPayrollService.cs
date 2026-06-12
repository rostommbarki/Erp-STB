using ERP_Platform_API.Application.DTOs.HR.Payroll;

namespace ERP_Platform_API.Application.Interfaces.HR
{
    public interface IPayrollService
    {
        Task<PayslipResponseDTO> GeneratePayslipAsync(PayslipGenerateDTO dto);
        Task<IEnumerable<PayslipResponseDTO>> GetPayslipsAsync(int? year = null, int? month = null);
        Task<PayslipResponseDTO> GetPayslipByIdAsync(int id);
        Task<IEnumerable<PayslipResponseDTO>> GetPayslipsByEmployeeAsync(int employeeId);
        Task<object> DeletePayslipAsync(int payslipId);
        Task<PayrollSummaryDTO> GetMonthlySummaryAsync(int year, int month);
        Task<byte[]> GeneratePayslipPdfAsync(int payslipId);
    }
}
