using ERP_Platform_API.Application.DTOs.HR.Attendance;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ERP_Platform_API.API.Controllers.HR
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AttendanceController(
        IAttendanceService attendanceService, 
        AppDbContext db) : ControllerBase
    {
        private readonly IAttendanceService _svc = attendanceService;
        private readonly AppDbContext _db = db;

        /// <summary>Record employee clock-in</summary>
        [HttpPost("clock-in")]
        public async Task<IActionResult> ClockIn([FromBody] ClockInDTO dto)
        {
            var employeeId = await GetEmployeeIdAsync();
            var result = await _svc.ClockInAsync(employeeId, dto);

            return Ok(result);
        }


        /// <summary>Record employee clock-out (calculates overtime automatically)</summary>
        [HttpPost("clock-out")]
        public async Task<IActionResult> ClockOut([FromBody] ClockOutDTO dto)
        {
            var employeeId = await GetEmployeeIdAsync();
            var result = await _svc.ClockOutAsync(employeeId, dto);

            return Ok(result);
        }


        /// <summary>Get today's attendance record for an employee</summary>
        [HttpGet("today/{employeeId:int}")]
        public async Task<IActionResult> GetTodayRecord(int employeeId)
        {
            var record = await _svc.GetTodayRecordAsync(employeeId);
            return record == null ? NotFound(new { message = "No clock-in found for today." }) : Ok(record);
        }

        /// <summary>Get today's attendance record for an employee</summary>
        [HttpGet("today/me")]
        public async Task<IActionResult> GetMyTodayRecord()
        {
            var employeeId = await GetEmployeeIdAsync();

            var record = await _svc.GetTodayRecordAsync(employeeId);
            
            return record == null ? NotFound(new { message = "No clock-in found for today." }) : Ok(record);
        }


        /// <summary>Get monthly attendance report for an employee</summary>
        [HttpGet("report/{employeeId:int}/{year:int}/{month:int}")]
        public async Task<IActionResult> GetMonthlyReport(int employeeId, int year, int month)
        {
            var result = await _svc.GetMonthlyReportAsync(employeeId, year, month);

            return Ok(result);
        }


        /// <summary>Get monthly attendance report for an entire department</summary>
        [HttpGet("report/department/{departmentId:int}/{year:int}/{month:int}")]
        public async Task<IActionResult> GetDepartmentReport(int departmentId, int year, int month)
        {
            var result = await _svc.GetDepartmentReportAsync(departmentId, year, month);

            return Ok(result);
        }

        /// <summary>Get monthly attendance report for an entire department</summary>
        [HttpGet("report/agency/{agencyId:int}/{year:int}/{month:int}")]
        public async Task<IActionResult> GetAgencyReport(int agencyId, int year, int month)
        {
            var result = await _svc.GetAgencyReportAsync(agencyId, year, month);

            return Ok(result);
        }


        /// <summary>Get paginated attendance records for an employee, optionally filtered by date range</summary>
        [HttpGet("{employeeId:int}")]
        public async Task<IActionResult> GetByDateRange(
            int employeeId,
            [FromQuery] DateOnly? from,
            [FromQuery] DateOnly? to,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            var result = await _svc.GetEmployeeAttendanceAsync(employeeId, from, to, pageNumber, pageSize);
            return Ok(result);
        }


        /// <summary>Get paginated attendance records for an employee, optionally filtered by date range</summary>
        [HttpGet("me")]
        public async Task<IActionResult> GetAuthenticatedEmployeeRecords(
            [FromQuery] DateOnly? from,
            [FromQuery] DateOnly? to,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            var employeeId = await GetEmployeeIdAsync();
            var result = await _svc.GetEmployeeAttendanceAsync(employeeId, from, to, pageNumber, pageSize);

            return Ok(result);
        }

        
        private async Task<int> GetEmployeeIdAsync()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdClaim, out var userId))
                throw new UnauthorizedAccessException("Invalid token.");

            var employee = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == userId)
                    ?? throw new UnauthorizedAccessException("Employee profile not found.");

            return employee.Id;
        }
    }
}
