using ERP_Platform_API.Application.DTOs.HR.Employee;
using ERP_Platform_API.Application.Interfaces.HR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ERP_Platform_API.API.Controllers.HR
{
    /// <summary>
    /// Employee Self-Service Portal — each employee can access their own data only.
    /// </summary>
    [Route("api/self-service")]
    [ApiController]
    [Authorize]
    public class SelfServiceController(
        ILeaveService leaveService,
        IPayrollService payrollService,
        IEmployeeService employeeService,
        IEvaluationService evaluationService) : ControllerBase
    {
        private readonly ILeaveService _leaveSvc = leaveService;
        private readonly IPayrollService _payrollSvc = payrollService;
        private readonly IEmployeeService _empSvc = employeeService;
        private readonly IEvaluationService _evalSvc = evaluationService;

        /// <summary>Get my leave balances for the current year</summary>
        [HttpGet("leave-balances")]
        public async Task<IActionResult> GetLeaveBalances([FromQuery] int? year)
        {
            var id = GetUserId();
            return Ok(await _leaveSvc.GetLeaveBalancesAsync(id, year ?? DateTime.UtcNow.Year));
        }

        /// <summary>Get my leave requests</summary>
        [HttpGet("leave-requests")]
        public async Task<IActionResult> GetMyLeaveRequests()
        {
            var id = GetUserId();
            return Ok(await _leaveSvc.GetAllLeaveRequestsAsync(id));
        }

        /// <summary>Get my payslips list</summary>
        [HttpGet("payslips")]
        public async Task<IActionResult> GetMyPayslips()
        {
            var id = GetUserId();
            return Ok(await _payrollSvc.GetPayslipsByEmployeeAsync(id));
        }

        /// <summary>Download a specific payslip PDF</summary>
        [HttpGet("payslips/{id:int}/pdf")]
        public async Task<IActionResult> DownloadPayslip(int id)
        {
            var pdfBytes = await _payrollSvc.GeneratePayslipPdfAsync(id);
            return File(pdfBytes, "application/pdf", $"bulletin_paie_{id}.pdf");
        }

        /// <summary>Get my evaluation history</summary>
        [HttpGet("evaluations")]
        public async Task<IActionResult> GetMyEvaluations()
        {
            var id = GetUserId();
            return Ok(await _evalSvc.GetEvaluationsByEmployeeAsync(id));
        }

        /// <summary>Get my personal profile</summary>
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            var id = GetUserId();
            return Ok(await _empSvc.GetByIdAsync(id));
        }

        /// <summary>Update my personal info (phone, address only)</summary>
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] EmployeePersonalUpdateDTO dto)
        {
            var id = GetUserId();
            var updateDto = new EmployeeUpdateDTO
            {
                Phone = dto.Phone,
                Address = dto.Address
            };
            return Ok(await _empSvc.UpdateEmployeeAsync(id, updateDto));
        }

        /// <summary>Upload my profile photo</summary>
        [HttpPost("profile/photo")]
        public async Task<IActionResult> UploadPhoto(IFormFile photo)
        {
            var id = GetUserId();
            var url = await _empSvc.UploadPhotoAsync(id, photo);
            return Ok(new { photoUrl = url });
        }

        private int GetUserId()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(claim, out var id) ? id : throw new UnauthorizedAccessException("Invalid token.");
        }
    }
}
