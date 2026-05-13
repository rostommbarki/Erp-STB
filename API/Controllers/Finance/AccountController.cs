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

        // Get All Accounts
        [HttpGet]
        public async Task<IActionResult> GetAllAccounts(
            int accountPlanId, 
            [FromQuery] bool asTree = false)
        {
            var result = await _svc.GetAllAsync(accountPlanId, asTree);

            return Ok(result);
        } 
    }
}