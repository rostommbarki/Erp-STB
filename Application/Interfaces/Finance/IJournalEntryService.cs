// Application/Interfaces/Finance/IJournalEntryService.cs
using ERP_Platform_API.Application.DTOs.Finance;

namespace ERP_Platform_API.Application.Interfaces.Finance
{
    public interface IJournalEntryService
    {
        Task<object> CreateAsync(CreateJournalEntryDTO dto, int postedByUserId);
        Task<object> GetAllAsync(JournalEntryFilterDTO filter);
        Task<object> GetByIdAsync(int id);
        Task<object> UpdateAsync(int id, UpdateJournalEntryDTO dto);
        Task<object> PostAsync(int id, int postedByUserId); // Draft → Posted
        Task<object> CancelAsync(int id, int postedByUserId); // Draft → Cancelled
        Task<object> DeleteAsync(int id); // Draft only
    }
}