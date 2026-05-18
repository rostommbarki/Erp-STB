using ERP_Platform_API.Application.DTOs.Finance;

namespace ERP_Platform_API.Application.Interfaces.Finance
{
    public interface IAccountService
    {
        Task<object> CreateAsync(CreateAccountDTO dto);
        Task<object> GetAccountsByPlanIdAsync(int accountPlanId, bool asTree = false);
        Task<object> UpdateAsync(int id, UpdateAccountDTO dto);
        Task<object> GetByIdAsync(int id);
        Task<object> DeleteAsync(int id);
        Task<IEnumerable<AccountResponseDTO>> ImportAccountsFromCsvAsync(int planId, Stream csvStream);
        Task<byte[]> ExportAccountsToCsvAsync(int planId);
    }
}