using ERP_Platform_API.Application.DTOs.Finance;
using ERP_Platform_API.Application.Interfaces.Finance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Controllers.Finance
{
    [ApiController]
    [Route("api/finance/journal-entries")]
    [Authorize]
    public class JournalEntryController(IJournalEntryService journalEntryService) : ControllerBase
    {
        private readonly IJournalEntryService _svc = journalEntryService;

        // Get the user using the token
        private int GetCurrentUserId() =>
            int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);


        // Create a Journal Entry (+ 2 lines (credit & debit))
        [HttpPost]
        public async Task<IActionResult> CreateJournalEntry([FromBody] CreateJournalEntryDTO dto)
        {
            var result = await _svc.CreateAsync(dto, GetCurrentUserId());

            return Created("", result);
        }

        // Get all Journal Entries
        [HttpGet]
        public async Task<IActionResult> GetAllJournalEntries(
            [FromQuery] JournalEntryFilterDTO filter
        ) {
            var result = await _svc.GetAllAsync(filter);

            return Ok(result);
        }

        // Get Journal By ID
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetJournalById(int id)
        {
            var result = await _svc.GetByIdAsync(id);

            return Ok(result);
        }

        // Update Journal Entry
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateJournalEntryDTO dto)
        {
            var result = await _svc.UpdateAsync(id, dto);

            return Ok(result);
        }

        // Mark a Journal as POSTED
        [HttpPost("{id:int}/post")]
        public async Task<IActionResult> Post(int id)
        {
            var result = await _svc.PostAsync(id, GetCurrentUserId());

            return Ok(result);
        }

        // Mark a Journal as CANCELLED
        [HttpPost("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            var result = await _svc.CancelAsync(id, GetCurrentUserId());

            return Ok(result);
        }

        // Delete a Journal
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _svc.DeleteAsync(id);

            return Ok(result);
        }
    }
}