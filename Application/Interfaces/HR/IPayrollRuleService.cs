using ERP_Platform_API.Application.DTOs.HR.Payroll;
using ERP_Platform_API.Application.Enums.HR;

namespace ERP_Platform_API.Application.Interfaces.HR
{
    public interface IPayrollRuleService
    {
        Task<IEnumerable<PayrollRuleResponseDTO>> GetAllAsync();
        Task<IEnumerable<PayrollRuleResponseDTO>> GetByCategoryAsync(PayrollRuleCategory category);
        Task<PayrollRuleResponseDTO> GetByCodeAsync(string code);
        Task<object> UpdateRuleAsync(int ruleId, UpdatePayrollRuleDTO dto);
        Task<Dictionary<string, PayrollRuleResponseDTO>> GetActiveRulesSnapshotAsync();  // Simple key-value dictionary for fast calculation lookup
    }
}
