using ERP_Platform_API.Application.DTOs.Finance;
using ERP_Platform_API.Application.Interfaces.Finance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Controllers.Finance
{
    [ApiController]
    [Route("api/finance/regulatory-reports")]
    [Authorize]
    public class RegulatoryReportController(IRegulatoryReportService reportService) : ControllerBase
    {
        private readonly IRegulatoryReportService _svc = reportService;

        private int GetCurrentUserId() =>
            int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

        [HttpPost("generate")]
        public async Task<IActionResult> Generate([FromBody] GenerateReportDTO dto)
        {
            var result = await _svc.GenerateAsync(dto, GetCurrentUserId());
            return Created("", result);
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] ReportFilterDTO filter)
        {
            var result = await _svc.GetAllAsync(filter);
            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _svc.GetByIdAsync(id);
            return Ok(result);
        }

        [HttpGet("{id:int}/verify")]
        public async Task<IActionResult> VerifyIntegrity(int id)
        {
            var result = await _svc.VerifyIntegrityAsync(id);
            return Ok(result);
        }
    }
}