namespace ERP_Platform_API.Application.DTOs.HR.Leave
{
    public class LeaveRequestCreateDTO
    {
        public int LeaveTypeId { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public string? Reason { get; set; }
    }

    public class UpdateLeaveRequestDTO
    {
        public int? LeaveTypeId { get; set; }
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public string? Reason { get; set; }
        public bool RemoveJustification { get; set; }
    }

    public class LeaveRequestActionDTO
    {
        public string? Note { get; set; }
    }

    public class LeaveRequestResponseDTO
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string? EmployeePhoto { get; set; }
        public string EmployeePosition { get; set; } = string.Empty;
        public int LeaveTypeId { get; set; }
        public string LeaveTypeName { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public decimal TotalDays { get; set; }
        public string? Reason { get; set; }
        public string? JustificationFileUrl { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? ManagerNote { get; set; }
        public string? HRNote { get; set; }
        public DateTime? ManagerActionAt { get; set; }
        public DateTime? HRActionAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class LeaveBalanceSummaryDTO
    {
        public int LeaveTypeId { get; set; }
        public string LeaveTypeName { get; set; } = string.Empty;
        public int Year { get; set; }
        public decimal AllocatedDays { get; set; }
        public decimal UsedDays { get; set; }
        public decimal PendingDays { get; set; }
        public decimal RemainingDays { get; set; }
    }

    public class TeamCalendarEntryDTO
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public string LeaveTypeName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }

    public class LeaveTypeCreateDTO
    {
        public required string Name { get; set; }
        public int AnnualAllowanceDays { get; set; }
        public bool IsCarryForward { get; set; }
        public bool RequiresJustification { get; set; }
    }

    public class LeaveTypeUpdateDTO
    {
        public string? Name                  { get; set; }
        public int?    AnnualAllowanceDays   { get; set; }
        public bool?   IsCarryForward        { get; set; }
        public bool?   RequiresJustification { get; set; }
    }

    public class LeaveTypeResponseDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int AnnualAllowanceDays { get; set; }
        public bool IsCarryForward { get; set; }
        public bool RequiresJustification { get; set; }
    }
}
