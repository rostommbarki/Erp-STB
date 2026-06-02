using ERP_Platform_API.Application.DTOs.HR.Employee;
using ERP_Platform_API.Application.Interfaces.HR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Controllers.HR
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class EmployeesController(IEmployeeService employeeService) : ControllerBase
    {
        private readonly IEmployeeService _svc = employeeService;

        // Get all employees (pagination + search + filtering)
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] EmployeeQueryParams query)
        {
            var result = await _svc.GetAllAsync(query);

            return Ok(result);
        }

        // Get all employees (no pagination or filters, mainly used for select dropdowns)
        [HttpGet("all")]
        public async Task<IActionResult> ListAllEmployees()
        {
            var result = await _svc.GetEmployeesListAsync();

            return Ok(result);
        }

        // Get single employee profile
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
            => Ok(await _svc.GetByIdAsync(id));

        // Create new employee record
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] EmployeeCreateDTO dto)
        {
            var result = await _svc.CreateEmployeeAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        // Update employee info (triggers automatic history recording)
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] EmployeeUpdateDTO dto)
            => Ok(await _svc.UpdateEmployeeAsync(id, dto));

        // Delete employee record
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _svc.DeleteAsync(id);
            
            return Ok(result);
        }

        // Upload employee photo
        [HttpPost("{id:int}/photo")]
        public async Task<IActionResult> UploadPhoto(int id, IFormFile photo)
        {
            var url = await _svc.UploadPhotoAsync(id, photo);
            return CreatedAtAction(nameof(UploadPhoto), new { photoUrl = url });
        }

        // Get interactive navigable org chart
        [HttpGet("org-chart")]
        public async Task<IActionResult> GetOrgChart()
            => Ok(await _svc.GetOrgChartAsync());

        // Get mutation and promotion history for an employee
        [HttpGet("{id:int}/history")]
        public async Task<IActionResult> GetHistory(int id)
            => Ok(await _svc.GetHistoryAsync(id));

        // Manually add a history entry for an employee
        [HttpPost("{id:int}/history")]
        public async Task<IActionResult> AddHistory(int id, [FromBody] EmployeeHistoryCreateDTO dto)
        {
            await _svc.AddHistoryAsync(id, dto);
            return CreatedAtAction(nameof(AddHistory), new { message = "History entry added." });
        }
    }
}
