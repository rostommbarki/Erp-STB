using ERP_Platform_API.Application.DTOs.Finance;

namespace ERP_Platform_API.Application.Interfaces.Finance
{
    public interface IAccountService
    {
        Task<object> CreateAsync(CreateAccountDTO dto);
        Task<object> GetAllAsync(int accountPlanId, bool asTree = false);
    }
}