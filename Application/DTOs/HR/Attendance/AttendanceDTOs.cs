namespace ERP_Platform_API.Application.DTOs.HR.Attendance
{
    public class ClockInDTO
    {
        public DateOnly Date { get; set; }
        // public TimeOnly ClockIn { get; set; }
        public string? Notes { get; set; }
    }

    public class ClockOutDTO
    {
        public DateOnly Date { get; set; }
        // public TimeOnly ClockOut { get; set; }
    }

    public class AttendanceRecordResponseDTO
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public DateOnly Date { get; set; }
        public TimeOnly? ClockIn { get; set; }
        public TimeOnly? ClockOut { get; set; }
        public int LateMinutes { get; set; }
        public int OvertimeMinutes { get; set; }
        public string? Notes { get; set; }
    }

    public class MonthlyAttendanceReportDTO
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public int Month { get; set; }
        public int Year { get; set; }
        public int WorkingDaysInMonth { get; set; }
        public int DaysPresent { get; set; }
        public int DaysAbsent { get; set; }
        public int TotalLateMinutes { get; set; }
        public int TotalOvertimeMinutes { get; set; }
        public List<AttendanceRecordResponseDTO> DailyRecords { get; set; } = [];
    }

    public class DepartmentAttendanceReportDTO
    {
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int Month { get; set; }
        public int Year { get; set; }
        public List<MonthlyAttendanceReportDTO> EmployeeReports { get; set; } = [];
    }

    public class AgencyAttendanceReportDTO
    {
        public int AgencyId { get; set; }
        public string AgencyName { get; set; } = string.Empty;
        public int Month { get; set; }
        public int Year { get; set; }
        public List<MonthlyAttendanceReportDTO> EmployeeReports { get; set; } = [];
    }
}
