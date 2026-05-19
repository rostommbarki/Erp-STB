using ERP_Platform_API.Application.DTOs.HR.Leave;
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
    public class LeavesController(ILeaveService leaveService, AppDbContext db) : ControllerBase
    {
        private readonly ILeaveService _svc = leaveService;
        private readonly AppDbContext _db = db;

        // ─── Leave Types ──────────────────────────────────────────────────────────

        /// <summary>Get all leave types (annual, sick, exceptional...)</summary>
        [HttpGet("types")]
        public async Task<IActionResult> GetLeaveTypes() => Ok(await _svc.GetLeaveTypesAsync());

        /// <summary>Create a new leave type (HR/Admin only)</summary>
        [Authorize(Roles = "Admin")][HttpPost("types")]
        public async Task<IActionResult> CreateLeaveType([FromBody] LeaveTypeCreateDTO dto)
            => Ok(await _svc.CreateLeaveTypeAsync(dto));

        // ─── Leave Requests ───────────────────────────────────────────────────────

        /// <summary>List all leave requests (HR view — can filter by employeeId/status)</summary>
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int? employeeId, [FromQuery] string? status)
            => Ok(await _svc.GetAllLeaveRequestsAsync(employeeId, status));

        /// <summary>Submit a new leave request (with optional justification file)</summary>
        [HttpPost]
        public async Task<IActionResult> Submit([FromForm] LeaveRequestCreateDTO dto, IFormFile? justification)
        {
            var employeeId = await GetEmployeeIdAsync();
            var result = await _svc.SubmitLeaveRequestAsync(employeeId, dto, justification);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        /// <summary>Get a specific leave request</summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
            => Ok(await _svc.GetLeaveRequestByIdAsync(id));

        /// <summary>Manager approves leave request (first level)</summary>
        [HttpPost("{id:int}/approve-manager")]
        public async Task<IActionResult> ApproveByManager(int id, [FromBody] LeaveRequestActionDTO dto)
        {
            var managerId = await GetEmployeeIdAsync();
            return Ok(await _svc.ApproveByManagerAsync(id, managerId, dto));
        }

        /// <summary>HR approves leave request (second level — after manager approval)</summary>
        [HttpPost("{id:int}/approve-hr")]
        public async Task<IActionResult> ApproveByHR(int id, [FromBody] LeaveRequestActionDTO dto)
        {
            var hrId = await GetEmployeeIdAsync();
            return Ok(await _svc.ApproveByHRAsync(id, hrId, dto));
        }

        /// <summary>Reject a leave request</summary>
        [HttpPost("{id:int}/reject")]
        public async Task<IActionResult> Reject(int id, [FromBody] LeaveRequestActionDTO dto)
        {
            var actorId = await GetEmployeeIdAsync();
            return Ok(await _svc.RejectLeaveAsync(id, actorId, dto));
        }

        /// <summary>Employee cancels their own request</summary>
        [HttpPost("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            var employeeId = await GetEmployeeIdAsync();
            return Ok(await _svc.CancelLeaveAsync(id, employeeId));
        }

        // ─── Balances ────────────────────────────────────────────────────────────

        /// <summary>Get leave balances for an employee</summary>
        [HttpGet("balances/{employeeId:int}")]
        public async Task<IActionResult> GetBalances(int employeeId, [FromQuery] int? year)
            => Ok(await _svc.GetLeaveBalancesAsync(employeeId, year));

        /// <summary>Initialize annual leave balances for an employee</summary>
        [HttpPost("balances/{employeeId:int}/initialize")]
        public async Task<IActionResult> InitializeBalances(int employeeId, [FromQuery] int year)
        {
            await _svc.InitializeLeaveBalancesAsync(employeeId, year);
            return Ok(new { message = $"Leave balances initialized for {year}." });
        }

        // ─── Team Calendar ───────────────────────────────────────────────────────

        /// <summary>Get team absence calendar for a department</summary>
        [HttpGet("calendar/{departmentId:int}")]
        public async Task<IActionResult> GetTeamCalendar(int departmentId, [FromQuery] int? month, [FromQuery] int? year)
            => Ok(await _svc.GetTeamCalendarAsync(departmentId, month, year));

        // ─── Helpers ──────────────────────────────────────────────────────────────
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
