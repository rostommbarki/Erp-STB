using ERP_Platform_API.Application.DTOs.Finance;
using ERP_Platform_API.Application.Interfaces.Finance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Controllers.Finance
{
    [ApiController]
    [Route("api/finance/budgets")]
    [Authorize]
    public class BudgetController(IBudgetService budgetService) : ControllerBase
    {
        private readonly IBudgetService _svc = budgetService;

        private int GetCurrentUserId() =>
            int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateBudgetDTO dto)
        {
            var result = await _svc.CreateAsync(dto);
            
            return Created("", result);
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] BudgetFilterDTO filter)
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

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateBudgetDTO dto)
        {
            var result = await _svc.UpdateAsync(id, dto);

            return Ok(result);
        }

        [HttpPost("{id:int}/approve")]
        public async Task<IActionResult> Approve(int id)
        {
            var result = await _svc.ApproveAsync(id, GetCurrentUserId());

            return Ok(result);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _svc.DeleteAsync(id);

            return Ok(result);
        }

        // ****** Budget Lines ******
        [HttpPost("{id:int}/lines")]
        public async Task<IActionResult> AddLine(int id, [FromBody] CreateBudgetLineDTO dto)
        {
            var result = await _svc.AddLineAsync(id, dto);

            return Created("", result);
        }

        [HttpPut("{id:int}/lines/{lineId:int}")]
        public async Task<IActionResult> UpdateLine(
            int id,
            int lineId,
            [FromBody] UpdateBudgetLineDTO dto)
        {
            var result = await _svc.UpdateLineAsync(id, lineId, dto);

            return Ok(result);
        }

        [HttpDelete("{id:int}/lines/{lineId:int}")]
        public async Task<IActionResult> DeleteLine(int id, int lineId)
        {
            var result = await _svc.DeleteLineAsync(id, lineId);

            return Ok(result);
        }

        // Acknowledge alert
        [HttpPost("{id:int}/alerts/{alertId:int}/acknowledge")]
        public async Task<IActionResult> AcknowledgeAlert(int id, int alertId)
        {
            var result = await _svc.AcknowledgeAlertAsync(id, alertId);

            return Ok(result);
        }
    }
}