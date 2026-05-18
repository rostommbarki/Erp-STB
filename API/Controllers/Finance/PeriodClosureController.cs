using ERP_Platform_API.Application.DTOs.Finance;
using ERP_Platform_API.Application.Interfaces.Finance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Controllers.Finance
{
    [ApiController]
    [Route("api/finance/period-closures")]
    [Authorize]
    public class PeriodClosureController(IPeriodClosureService closureService) : ControllerBase
    {
        private readonly IPeriodClosureService _svc = closureService;

        private int GetCurrentUserId() =>
            int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

        [HttpPost]
        public async Task<IActionResult> Initiate([FromBody] InitiateClosureDTO dto)
        {
            var result = await _svc.InitiateAsync(dto, GetCurrentUserId());
            return Created("", result);
        }

        [HttpPost("{id:int}/run-validations")]
        public async Task<IActionResult> RunAutoValidations(int id)
        {
            var result = await _svc.RunAutoValidationsAsync(id);
            return Ok(result);
        }

        [HttpPost("{id:int}/complete-step")]
        public async Task<IActionResult> CompleteStep(
            int id,
            [FromBody] CompleteChecklistStepDTO dto)
        {
            var result = await _svc.CompleteStepAsync(id, dto, GetCurrentUserId());
            return Ok(result);
        }

        [HttpPost("{id:int}/finalize")]
        public async Task<IActionResult> Finalize(int id)
        {
            var result = await _svc.FinalizeAsync(id, GetCurrentUserId());
            return Ok(result);
        }

        [HttpPost("{id:int}/reopen")]
        public async Task<IActionResult> Reopen(int id, [FromBody] ReopenClosureDTO dto)
        {
            var result = await _svc.ReopenAsync(id, dto, GetCurrentUserId());
            return Ok(result);
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] PeriodClosureFilterDTO filter)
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
    }
}