using ERP_Platform_API.Application.Enums.Finance;

namespace ERP_Platform_API.Application.DTOs.Finance
{
    // Initiate
    public class InitiateClosureDTO
    {
        public int Month { get; set; } // 1-12, ignored for annual
        public int Year { get; set; }
        public ClosureType Type { get; set; }
    }

    // Complete a checklist step
    public class CompleteChecklistStepDTO
    {
        public int StepId { get; set; }
        public string? Notes { get; set; }
    }

    // Reopen
    public class ReopenClosureDTO
    {
        public string Reason { get; set; } = string.Empty;
    }

    // Filter
    public class PeriodClosureFilterDTO
    {
        public int? Year { get; set; }
        public ClosureType? Type { get; set; }
        public ClosureStatus? Status { get; set; }
    }
}