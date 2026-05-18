using ERP_Platform_API.Application.DTOs.Finance;

namespace ERP_Platform_API.Application.Interfaces.Finance
{
    public interface IBudgetService
    {
        Task<object> CreateAsync(CreateBudgetDTO dto);
        Task<object> GetAllAsync(BudgetFilterDTO filter);
        Task<object> GetByIdAsync(int id);
        Task<object> UpdateAsync(int id, UpdateBudgetDTO dto);
        Task<object> ApproveAsync(int id, int approvedByUserId);
        Task<object> DeleteAsync(int id);

        // Budget lines
        Task<object> AddLineAsync(int budgetId, CreateBudgetLineDTO dto);
        Task<object> UpdateLineAsync(int budgetId, int lineId, UpdateBudgetLineDTO dto);
        Task<object> DeleteLineAsync(int budgetId, int lineId);

        // Called internally from JournalEntryService when an entry is posted
        Task UpdateConsumptionAsync(int accountId, decimal debitAmount, decimal creditAmount);

        // Acknowledge Alert (mark an alert as read that's it)
        Task<object> AcknowledgeAlertAsync(int budgetId, int alertId);
    }
}