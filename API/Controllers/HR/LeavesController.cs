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

        // Get all leave types (annual, sick, exceptional...)
        [HttpGet("types")]
        public async Task<IActionResult> GetLeaveTypes() => Ok(await _svc.GetLeaveTypesAsync());

        [HttpGet("types/{typeId:int}")]
        public async Task<IActionResult> GetLeaveTypeById(int typeId)
        {
            var result = await _svc.GetLeaveTypeByIdAsync(typeId);

            return Ok(result);
        }

        // Create a new leave type (HR/Admin only)
        [Authorize(Roles = "Admin,HR")]
        [HttpPost("types")]
        public async Task<IActionResult> CreateLeaveType([FromBody] LeaveTypeCreateDTO dto)
            => Ok(await _svc.CreateLeaveTypeAsync(dto));

        [HttpPatch("types/{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] LeaveTypeUpdateDTO dto)
        {
            var result = await _svc.UpdateLeaveTypeAsync(id, dto);
            return Ok(result);
        }

        [HttpDelete("types/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _svc.DeleteLeaveTypeAsync(id);
            return Ok(result);
        }



        // ─── Leave Requests ───────────────────────────────────────────────────────

        // List all leave requests (HR view — can filter by employeeId/status)
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int? employeeId, [FromQuery] string? status)
            => Ok(await _svc.GetAllLeaveRequestsAsync(employeeId, status));

        [HttpGet("me")]
        public async Task<IActionResult> GetAuthenticatedUserRequests()
        {
            var employeeId = await GetEmployeeIdAsync();
            var result = await _svc.GetAuthenticatedUserRequestsAsync(employeeId);

            return Ok(result);
        }

        // Submit a new leave request
        [HttpPost]
        public async Task<IActionResult> Submit([FromForm] LeaveRequestCreateDTO dto, IFormFile? justification)
        {
            var employeeId = await GetEmployeeIdAsync();
            var result = await _svc.SubmitLeaveRequestAsync(employeeId, dto, justification);

            return Created("", result);
        }

        [HttpPut("{requestId:int}")]
        public async Task<IActionResult> UpdateRequest(int requestId, [FromForm] UpdateLeaveRequestDTO dto, IFormFile? justification)
        {
            var employeeId = await GetEmployeeIdAsync();
            var result = await _svc.UpdateLeaveRequestAsync(requestId, employeeId, dto, justification);

            return Ok(result);
        }

        // Get a specific leave request
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
            => Ok(await _svc.GetLeaveRequestByIdAsync(id));


        // Manager approves leave request (first level)
        [HttpPost("{id:int}/approve-manager")]
        public async Task<IActionResult> ApproveByManager(int id, [FromBody] LeaveRequestActionDTO dto)
        {
            var managerId = await GetEmployeeIdAsync();
            var result = await _svc.ApproveByManagerAsync(id, managerId, dto);

            return Ok(result);
        }

        // HR approves leave request (second level — after manager approval)
        [HttpPost("{id:int}/approve-hr")]
        public async Task<IActionResult> ApproveByHR(int id, [FromBody] LeaveRequestActionDTO dto)
        {
            var hrId = await GetEmployeeIdAsync();
            var result = await _svc.ApproveByHRAsync(id, hrId, dto);

            return Ok(result);
        }

        // Reject a leave request
        [HttpPost("{id:int}/reject")]
        public async Task<IActionResult> Reject(int id, [FromBody] LeaveRequestActionDTO dto)
        {
            var actorId = await GetEmployeeIdAsync();
            var result = await _svc.RejectLeaveAsync(id, actorId, dto);

            return Ok(result);
        }

        // Employee cancels their own request
        [HttpPost("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            var employeeId = await GetEmployeeIdAsync();
            var result = await _svc.CancelLeaveAsync(id, employeeId);

            return Ok(result);
        }

        // ─── Balances ────────────────────────────────────────────────────────────

        // Get leave balances for an employee
        [HttpGet("balances/{employeeId:int}")]
        public async Task<IActionResult> GetBalances(int employeeId, [FromQuery] int? year)
            => Ok(await _svc.GetLeaveBalancesAsync(employeeId, year));


        // Get leave balances of the current authenticated Employee
        [HttpGet("my-balance")]
        public async Task<IActionResult> GetAuthenticatedEmployeeBalances([FromQuery] int? year)
        {
            var employeeId = await GetEmployeeIdAsync();
            var result = await _svc.GetLeaveBalancesAsync(employeeId, year);

            return Ok(result);
        }

        // Initialize annual leave balances for an employee
        [HttpPost("balances/{employeeId:int}/initialize")]
        public async Task<IActionResult> InitializeBalances(int employeeId, [FromQuery] int year)
        {
            await _svc.InitializeLeaveBalancesAsync(employeeId, year);
            return Ok(new { message = $"Leave balances initialized for {year}." });
        }

        // ─── Team Calendar ───────────────────────────────────────────────────────

        // Get team absence calendar for a department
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
