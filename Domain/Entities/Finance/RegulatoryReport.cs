using ERP_Platform_API.Application.Enums.Finance;

namespace ERP_Platform_API.Domain.Entities.Finance
{
    public class RegulatoryReport : BaseEntity
    {
        public int Id { get; set; }
        public ReportType ReportType { get; set; }
        public int FiscalYear { get; set; }
        public DateTime GeneratedAt { get; set; }
        public int GeneratedByUserId { get; set; }
        public User GeneratedBy { get; set; } = null!;

        // Certified timestamp — hash of report content + generation time
        // Proves the report hasn't been tampered with after generation
        public required string ContentHash { get; set; }

        // Snapshot of the report data at generation time stored as JSON
        // Ensures the archived report is immutable even if GL data changes
        public required string ReportDataJson { get; set; }

        public bool IsArchived { get; set; } = true;
    }
}