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

        [HttpPost("import")]
        public async Task<IActionResult> ImportAccounts(int planId, IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("CSV File required");
            using var stream = file.OpenReadStream();

            var result = await _svc.ImportAccountsFromCsvAsync(planId, stream);

            return Ok(new { 
                message = $"{result.Count()} imported accounts", 
                comptes = result 
            });
        }

        [HttpGet("export")]
        public async Task<IActionResult> ExportAccounts(int planId)
        {
            var csv = await _svc.ExportAccountsToCsvAsync(planId);
            return File(csv, "text/csv", $"plan_comptable_{planId}.csv");
        }
    }
}