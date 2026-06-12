using ERP_Platform_API.Application.DTOs.HR.Payroll;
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
    public class PayrollController(IPayrollService payrollService, AppDbContext db) : ControllerBase
    {
        private readonly IPayrollService _svc = payrollService;
        private readonly AppDbContext _db = db;

        /// <summary>Generate payslip for an employee for a given month (Tunisian rules)</summary>
        [HttpPost("generate")]
        public async Task<IActionResult> Generate([FromBody] PayslipGenerateDTO dto)
            => Ok(await _svc.GeneratePayslipAsync(dto));

        [HttpGet("all")]
        public async Task<ActionResult<IEnumerable<PayslipResponseDTO>>> GetPayslips([FromQuery] int? year, [FromQuery] int? month)
        {
            var payslips = await _svc.GetPayslipsAsync(year, month);
            return Ok(payslips);
        }

        /// <summary>Get a payslip by ID</summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
            => Ok(await _svc.GetPayslipByIdAsync(id));

        /// <summary>Get all payslips for a specific employee</summary>
        [HttpGet("employee")]
        public async Task<IActionResult> GetByEmployee()
        {
            var employeeId = await GetEmployeeIdAsync();
            var result = await _svc.GetPayslipsByEmployeeAsync(employeeId);

            return Ok(result);
        }

        /// <summary>Get monthly payroll summary for all employees (HR view)</summary>
        [HttpGet("summary/{year:int}/{month:int}")]
        public async Task<IActionResult> GetMonthlySummary(int year, int month)
            => Ok(await _svc.GetMonthlySummaryAsync(year, month));

        /// <summary>Download payslip as PDF</summary>
        [HttpGet("{id:int}/pdf")]
        public async Task<IActionResult> GetPdf(int id)
        {
            var pdfBytes = await _svc.GeneratePayslipPdfAsync(id);
            return File(pdfBytes, "application/pdf", $"payslip_{id}.pdf");
        }

        /// <summary>Get my payslips (self-service)</summary>
        [HttpGet("me")]
        public async Task<IActionResult> GetMyPayslips()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId))
                return Unauthorized();
            return Ok(await _svc.GetPayslipsByEmployeeAsync(userId));
        }

        // Delete a Payslip
        [HttpDelete("{payslipId:int}")]
        public async Task<IActionResult> DeletePayslip(int payslipId)
        {
            var result = await _svc.DeletePayslipAsync(payslipId);

            return Ok(result);
        }

        // Helpers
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
