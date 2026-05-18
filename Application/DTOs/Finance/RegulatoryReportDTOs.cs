using ERP_Platform_API.Application.Enums.Finance;

namespace ERP_Platform_API.Application.DTOs.Finance
{
    public class GenerateReportDTO
    {
        public ReportType ReportType { get; set; }
        public int FiscalYear { get; set; }

        // When true, compares with previous year side by side
        public bool IncludeComparative { get; set; } = true;
    }

    public class ReportFilterDTO
    {
        public ReportType? ReportType { get; set; }
        public int? FiscalYear { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}