using ERP_Platform_API.Application.DTOs.HR.Contract;
using ERP_Platform_API.Application.Interfaces.HR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Controllers.HR
{
    [ApiController]
    [Route("api/hr/contracts")]
    [Authorize] // Ajustez les rôles si nécessaire, ex: [Authorize(Roles = "Admin,HR")]
    public class ContractsController(IContractService contractService) : ControllerBase
    {
        private readonly IContractService _contractService = contractService;

        // ── Contrats ────────────────────────────────────────────────────────

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ContractCreateDTO dto)
        {
            return Ok(await _contractService.CreateAsync(dto));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            return Ok(await _contractService.GetByIdAsync(id));
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] ContractFilterDTO filter)
        {
            return Ok(await _contractService.GetAllAsync(filter));
        }

        [HttpGet("employee/{employeeId}")]
        public async Task<IActionResult> GetByEmployee(int employeeId)
        {
            return Ok(await _contractService.GetByEmployeeAsync(employeeId));
        }

        [HttpGet("employee/{employeeId}/active")]
        public async Task<IActionResult> GetActiveContract(int employeeId)
        {
            var contract = await _contractService.GetActiveContractAsync(employeeId);
            if (contract == null) return NotFound(new { message = "No active contract found for this employee." });
            return Ok(contract);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] ContractUpdateDTO dto)
        {
            return Ok(await _contractService.UpdateAsync(id, dto));
        }

        [HttpPost("{id}/renew")]
        public async Task<IActionResult> Renew(int id, [FromBody] ContractRenewDTO dto)
        {
            return Ok(await _contractService.RenewAsync(id, dto));
        }

        [HttpPost("{id}/terminate")]
        public async Task<IActionResult> Terminate(int id, [FromBody] string reason)
        {
            return Ok(await _contractService.TerminateAsync(id, reason));
        }

        [HttpPost("{id}/document")]
        public async Task<IActionResult> UploadDocument(int id, IFormFile document)
        {
            if (document == null || document.Length == 0)
                return BadRequest("No document uploaded.");

            var ext = Path.GetExtension(document.FileName).ToLower();
            if (ext != ".pdf")
                return BadRequest("Only PDF documents are allowed.");

            return Ok(await _contractService.UploadDocumentAsync(id, document));
        }

        // ── Avenants ────────────────────────────────────────────────────────

        [HttpPost("{contractId}/amendments")]
        public async Task<IActionResult> AddAmendment(int contractId, [FromBody] AmendmentCreateDTO dto)
        {
            return Ok(await _contractService.AddAmendmentAsync(contractId, dto));
        }

        [HttpGet("{contractId}/amendments")]
        public async Task<IActionResult> GetAmendments(int contractId)
        {
            return Ok(await _contractService.GetAmendmentsAsync(contractId));
        }

        [HttpPost("{contractId}/amendments/{amendmentId}/document")]
        public async Task<IActionResult> UploadAmendmentDocument(int contractId, int amendmentId, IFormFile document)
        {
            if (document == null || document.Length == 0)
                return BadRequest("No document uploaded.");

            var ext = Path.GetExtension(document.FileName).ToLower();
            if (ext != ".pdf")
                return BadRequest("Only PDF documents are allowed.");

            return Ok(await _contractService.UploadAmendmentDocumentAsync(contractId, amendmentId, document));
        }

        // ── Alertes ─────────────────────────────────────────────────────────

        [HttpGet("expiring")]
        public async Task<IActionResult> GetExpiringContracts([FromQuery] int days = 30)
        {
            return Ok(await _contractService.GetExpiringContractsAsync(days));
        }
    }
}
