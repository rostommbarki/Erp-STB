using ERP_Platform_API.Application.DTOs.Common;
using ERP_Platform_API.Application.DTOs.HR.Attendance;

namespace ERP_Platform_API.Application.Interfaces.HR
{
    public interface IAttendanceService
    {
        Task<AttendanceRecordResponseDTO> ClockInAsync(int EmployeeId, ClockInDTO dto);
        Task<AttendanceRecordResponseDTO> ClockOutAsync(int EmployeeId, ClockOutDTO dto);
        Task<AttendanceRecordResponseDTO?> GetTodayRecordAsync(int employeeId);
        Task<MonthlyAttendanceReportDTO> GetMonthlyReportAsync(int employeeId, int year, int month);
        Task<DepartmentAttendanceReportDTO> GetDepartmentReportAsync(int departmentId, int year, int month);
        Task<AgencyAttendanceReportDTO> GetAgencyReportAsync(int agencyId, int year, int month);
        Task<PagedResult<AttendanceRecordResponseDTO>> GetEmployeeAttendanceAsync(
            int employeeId,
            DateOnly? from,
            DateOnly? to,
            int pageNumber,
            int pageSize
        );
    }
}
