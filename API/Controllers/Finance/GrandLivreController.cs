using ERP_Platform_API.Application.DTOs.Finance;
using ERP_Platform_API.Application.Interfaces.Finance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Controllers.Finance
{
    [ApiController]
    [Route("api/finance/gl")]
    [Authorize]
    public class GrandLivreController(IGrandLivreService glService) : ControllerBase
    {
        private readonly IGrandLivreService _svc = glService;

        [HttpGet("ledger")]
        public async Task<IActionResult> GetAccountLedger(
            [FromQuery] AccountLedgerFilterDTO filter)
        {
            var result = await _svc.GetAccountLedgerAsync(filter);
            
            return Ok(result);
        }

        [HttpGet("balance-generale")]
        public async Task<IActionResult> GetBalanceGenerale(
            [FromQuery] BalanceGeneraleFilterDTO filter)
        {
            var result = await _svc.GetBalanceGeneraleAsync(filter);

            return Ok(result);
        }

        [HttpGet("balance-agee")]
        public async Task<IActionResult> GetBalanceAgee(
            [FromQuery] BalanceAgeeFilterDTO filter)
        {
            var result = await _svc.GetBalanceAgeeAsync(filter);

            return Ok(result);
        }
    }
}