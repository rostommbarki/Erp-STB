using ERP_Platform_API.Application.DTOs.HR.Salary;
using ERP_Platform_API.Application.Interfaces.HR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Controllers.HR
{
    [ApiController]
    [Route("api/hr/salary-structures")]
    [Authorize] // Ajustez avec [Authorize(Roles = "Admin,HR")] si besoin
    public class SalaryStructuresController(ISalaryStructureService structureService) : ControllerBase
    {
        private readonly ISalaryStructureService _structureService = structureService;

        // ── Structures ──────────────────────────────────────────────────

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] SalaryStructureCreateDTO dto)
        {
            return Ok(await _structureService.CreateStructureAsync(dto));
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            return Ok(await _structureService.GetAllStructuresAsync());
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            return Ok(await _structureService.GetStructureByIdAsync(id));
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] SalaryStructureUpdateDTO dto)
        {
            return Ok(await _structureService.UpdateStructureAsync(id, dto));
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            return Ok(await _structureService.DeleteStructureAsync(id));
        }

        // ── Components ──────────────────────────────────────────────────

        [HttpPost("{id}/components")]
        public async Task<IActionResult> AddComponent(int id, [FromBody] SalaryComponentCreateDTO dto)
        {
            return Ok(await _structureService.AddComponentAsync(id, dto));
        }

        [HttpPut("{id}/components/{componentId}")]
        public async Task<IActionResult> UpdateComponent(int id, int componentId, [FromBody] SalaryComponentUpdateDTO dto)
        {
            return Ok(await _structureService.UpdateComponentAsync(id, componentId, dto));
        }

        [HttpDelete("{id}/components/{componentId}")]
        public async Task<IActionResult> DeleteComponent(int id, int componentId)
        {
            return Ok(await _structureService.DeleteComponentAsync(id, componentId));
        }

        // ── Simulation ──────────────────────────────────────────────────

        [HttpGet("{id}/simulate")]
        public async Task<IActionResult> Simulate(int id, [FromQuery] decimal baseSalary)
        {
            if (baseSalary <= 0) return BadRequest("Base salary must be greater than zero.");
            return Ok(await _structureService.SimulateSalaryAsync(id, baseSalary));
        }
    }
}
