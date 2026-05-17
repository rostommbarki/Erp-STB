using ERP_Platform_API.Application.DTOs.Finance;

namespace ERP_Platform_API.Application.Interfaces.Finance
{
    public interface IAccountMatchingService
    {
        // Get all unlettered lines for a given account — used to pick lines to match
        Task<object> GetUnmatchedLinesAsync(int accountId);

        // Create a new matching group from selected lines
        Task<object> MatchAsync(CreateMatchingDTO dto, int userId);

        // Reverse (délettrage) an existing matching
        Task<object> UnmatchAsync(int matchingId, int userId);

        // Get all matchings with filters
        Task<object> GetAllAsync(MatchingFilterDTO filter);

        // Get a single matching with its lines
        Task<object> GetByIdAsync(int matchingId);
    }
}