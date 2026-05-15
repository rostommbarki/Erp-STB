using ERP_Platform_API.Application.DTOs.Finance;
using ERP_Platform_API.Application.Interfaces.Finance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Controllers.Finance
{
    [Route("api/account-plans/{accountPlanId:int}/accounts")]
    [ApiController]
    [Authorize]
    public class AccountController(IAccountService accountService) : ControllerBase
    {
        private readonly IAccountService _svc = accountService;

        // Create an Account
        [HttpPost]
        public async Task<IActionResult> CreateAccount(CreateAccountDTO dto)
        {
            var result = await _svc.CreateAsync(dto);

            return Created("", result);
        }

        // Get All Accounts by Plan ID
        [HttpGet]
        public async Task<IActionResult> GetAccountsByPlanId(
            int accountPlanId, 
            [FromQuery] bool asTree = false)
        {
            var result = await _svc.GetAccountsByPlanIdAsync(accountPlanId, asTree);

            return Ok(result);
        } 

        // Update an Account Endpoint
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateAccount(int id, [FromBody] UpdateAccountDTO dto)
        {
            var result = await _svc.UpdateAsync(id, dto);

            return Ok(result);
        }

        // Delete an Account Endpoint
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteAccount(int id)
        {
            var result = await _svc.DeleteAsync(id);

            return Ok(result);
        }

        // Get an Account by ID Endpoint
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetAccountById(int id)
        {
            var result = await _svc.GetByIdAsync(id);

            return Ok(result);
        }
    }
}