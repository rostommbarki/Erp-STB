using ERP_Platform_API.Application.DTOs.Finance;

namespace ERP_Platform_API.Application.Interfaces.Finance
{
    public interface IRegulatoryReportService
    {
        // Generate and auto-archive a report
        Task<object> GenerateAsync(GenerateReportDTO dto, int userId);

        // Retrieve archived reports list
        Task<object> GetAllAsync(ReportFilterDTO filter);

        // Retrieve a specific archived report by id — returns the frozen snapshot
        Task<object> GetByIdAsync(int reportId);

        // Verify a report's content hash — proves it hasn't been tampered with
        Task<object> VerifyIntegrityAsync(int reportId);
    }
}