using ERP_Platform_API.Application.DTOs.Common;
using ERP_Platform_API.Application.DTOs.HR.Contract;

namespace ERP_Platform_API.Application.Interfaces.HR
{
    public interface IContractService
    {
        // ── Contracts ────────────────────────────────────────────────────
        Task<object> CreateAsync(ContractCreateDTO dto);
        Task<object> GetByIdAsync(int id);
        Task<PagedResult<ContractResponseDTO>> GetAllAsync(ContractFilterDTO filter);
        Task<IEnumerable<ContractResponseDTO>> GetByEmployeeAsync(int employeeId);
        Task<ContractResponseDTO?> GetActiveContractAsync(int employeeId);
        Task<object> UpdateAsync(int contractId, ContractUpdateDTO dto);
        Task<object> RenewAsync(int contractId, ContractRenewDTO dto);
        Task<object> TerminateAsync(int contractId, string reason);
        Task<object> UploadDocumentAsync(int contractId, IFormFile document);

        // ── Amendments ───────────────────────────────────────────────────
        Task<object> AddAmendmentAsync(int contractId, AmendmentCreateDTO dto);
        Task<IEnumerable<AmendmentResponseDTO>> GetAmendmentsAsync(int contractId);
        Task<object> UploadAmendmentDocumentAsync(int contractId, int amendmentId, IFormFile document);

        // ── Alerts ───────────────────────────────────────────────────────
        Task<IEnumerable<ExpiringContractDTO>> GetExpiringContractsAsync(int daysBeforeExpiry = 30);
    }
}
