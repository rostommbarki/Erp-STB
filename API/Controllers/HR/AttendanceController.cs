using ERP_Platform_API.Application.DTOs.HR.Attendance;
using ERP_Platform_API.Application.Interfaces.HR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Controllers.HR
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AttendanceController(IAttendanceService attendanceService) : ControllerBase
    {
        private readonly IAttendanceService _svc = attendanceService;

        /// <summary>Record employee clock-in</summary>
        [HttpPost("clock-in")]
        public async Task<IActionResult> ClockIn([FromBody] ClockInDTO dto)
            => Ok(await _svc.ClockInAsync(dto));

        /// <summary>Record employee clock-out (calculates overtime automatically)</summary>
        [HttpPost("clock-out")]
        public async Task<IActionResult> ClockOut([FromBody] ClockOutDTO dto)
            => Ok(await _svc.ClockOutAsync(dto));

        /// <summary>Get today's attendance record for an employee</summary>
        [HttpGet("today/{employeeId:int}")]
        public async Task<IActionResult> GetTodayRecord(int employeeId)
        {
            var record = await _svc.GetTodayRecordAsync(employeeId);
            return record == null ? NotFound(new { message = "No clock-in found for today." }) : Ok(record);
        }

        /// <summary>Get monthly attendance report for an employee</summary>
        [HttpGet("report/{employeeId:int}/{year:int}/{month:int}")]
        public async Task<IActionResult> GetMonthlyReport(int employeeId, int year, int month)
            => Ok(await _svc.GetMonthlyReportAsync(employeeId, year, month));

        /// <summary>Get monthly attendance report for an entire department</summary>
        [HttpGet("report/department/{departmentId:int}/{year:int}/{month:int}")]
        public async Task<IActionResult> GetDepartmentReport(int departmentId, int year, int month)
            => Ok(await _svc.GetDepartmentReportAsync(departmentId, year, month));

        /// <summary>Get attendance records for an employee within a date range</summary>
        [HttpGet("{employeeId:int}")]
        public async Task<IActionResult> GetByDateRange(int employeeId,
            [FromQuery] DateOnly from, [FromQuery] DateOnly to)
            => Ok(await _svc.GetEmployeeAttendanceAsync(employeeId, from, to));
    }
}
