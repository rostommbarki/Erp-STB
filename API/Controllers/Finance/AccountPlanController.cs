using ERP_Platform_API.Application.DTOs.Finance;
using ERP_Platform_API.Application.Interfaces.Finance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Controllers.Finance
{
    [ApiController]
    [Route("api/account-plan")]
    [Authorize]
    public class AccountPlanController(IAccountPlanService accountPlanService) : ControllerBase
    {
        private readonly IAccountPlanService _svc = accountPlanService;

        // Create an Account plan
        [HttpPost]
        public async Task<IActionResult> CreateAccountPlan([FromBody] CreateAccountPlanDTO dto)
        {
            var result = await _svc.CreateAsync(dto);

            return Created("", result);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAccountPlan(
            int id, 
            [FromBody] UpdateAccountPlanDTO dto)
        {
            var result = await _svc.UpdateAsync(id, dto);

            return Ok(result);
        }

        [HttpGet]
        public async Task<IActionResult> GetAllAccountPlans()
        {
            var result = await _svc.GetAllAsync();

            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetAccountPlanById(int id)
        {
            var result = await _svc.GetByIdAsync(id);

            return Ok(result);
        } 

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAccountPlan(int id)
        {
            var result = await _svc.DeleteAsync(id);

            return Ok(result);
        } 
    }
}