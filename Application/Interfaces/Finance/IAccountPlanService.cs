using ERP_Platform_API.Application.DTOs.Finance;

namespace ERP_Platform_API.Application.Interfaces.Finance
{
    public interface IAccountPlanService
    {
        Task<object> CreateAsync(CreateAccountPlanDTO dto); 
        Task<object> UpdateAsync(int AccountPlanId, UpdateAccountPlanDTO dto);
        Task<object> GetAllAsync();
        Task<object> GetByIdAsync(int id);
        Task<object> DeleteAsync(int id);
    }
}