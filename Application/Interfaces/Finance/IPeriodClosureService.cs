using ERP_Platform_API.Application.DTOs.Finance;

namespace ERP_Platform_API.Application.Interfaces.Finance
{
    public interface IPeriodClosureService
    {
        // Initiate a new closure — seeds checklist automatically
        Task<object> InitiateAsync(InitiateClosureDTO dto, int initiatedByUserId);

        // Run all auto-validated steps and return their results
        Task<object> RunAutoValidationsAsync(int closureId);

        // Complete a manual checklist step
        Task<object> CompleteStepAsync(int closureId, CompleteChecklistStepDTO dto, int userId);

        // Finalize — locks the period if all steps are complete
        Task<object> FinalizeAsync(int closureId, int userId);

        // Reopen a closed period (admin only)
        Task<object> ReopenAsync(int closureId, ReopenClosureDTO dto, int userId);

        Task<object> GetAllAsync(PeriodClosureFilterDTO filter);
        Task<object> GetByIdAsync(int closureId);
    }
}