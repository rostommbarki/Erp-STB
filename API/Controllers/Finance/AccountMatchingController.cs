using ERP_Platform_API.Application.DTOs.Finance;
using ERP_Platform_API.Application.Interfaces.Finance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Controllers.Finance
{
    [ApiController]
    [Route("api/finance/matching")]
    [Authorize]
    public class AccountMatchingController(IAccountMatchingService matchingService) : ControllerBase
    {
        private readonly IAccountMatchingService _svc = matchingService;

        private int GetCurrentUserId()
        {
            var claimValue = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            Console.WriteLine($"CLAIM VALUE newwwww = {claimValue}");

            return int.Parse(claimValue!);
        }


        // Get all unlettered lines for an account — called before creating a matching
        [HttpGet("accounts/{accountId:int}/unmatched-lines")]
        public async Task<IActionResult> GetUnmatchedLines(int accountId)
        {
            var result = await _svc.GetUnmatchedLinesAsync(accountId);
            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Match([FromBody] CreateMatchingDTO dto)
        {
            var result = await _svc.MatchAsync(dto, GetCurrentUserId());
            return Created("", result);
        }

        [HttpPost("{matchingId:int}/unmatch")]
        public async Task<IActionResult> Unmatch(int matchingId)
        {
            var result = await _svc.UnmatchAsync(matchingId, GetCurrentUserId());
            return Ok(result);
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] MatchingFilterDTO filter)
        {
            var result = await _svc.GetAllAsync(filter);
            return Ok(result);
        }

        [HttpGet("{matchingId:int}")]
        public async Task<IActionResult> GetById(int matchingId)
        {
            var result = await _svc.GetByIdAsync(matchingId);
            return Ok(result);
        }
    }
}