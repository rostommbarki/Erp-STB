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

        /// <summary>Get all employees (optionally filter by department or agency)</summary>
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int? departmentId, [FromQuery] int? agencyId)
            => Ok(await _svc.GetAllAsync(departmentId, agencyId));

        /// <summary>Get single employee profile</summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
            => Ok(await _svc.GetByIdAsync(id));

        /// <summary>Create new employee record</summary>
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] EmployeeCreateDTO dto)
        {
            var result = await _svc.CreateEmployeeAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        /// <summary>Update employee info (triggers automatic history recording)</summary>
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] EmployeeUpdateDTO dto)
            => Ok(await _svc.UpdateEmployeeAsync(id, dto));

        /// <summary>Delete employee record</summary>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _svc.DeleteAsync(id);
            return NoContent();
        }

        /// <summary>Upload employee photo</summary>
        [HttpPost("{id:int}/photo")]
        public async Task<IActionResult> UploadPhoto(int id, IFormFile photo)
        {
            var url = await _svc.UploadPhotoAsync(id, photo);
            return CreatedAtAction(nameof(UploadPhoto), new { photoUrl = url });
        }

        /// <summary>Get interactive navigable org chart</summary>
        [HttpGet("org-chart")]
        public async Task<IActionResult> GetOrgChart()
            => Ok(await _svc.GetOrgChartAsync());

        /// <summary>Get mutation and promotion history for an employee</summary>
        [HttpGet("{id:int}/history")]
        public async Task<IActionResult> GetHistory(int id)
            => Ok(await _svc.GetHistoryAsync(id));

        /// <summary>Manually add a history entry for an employee</summary>
        [HttpPost("{id:int}/history")]
        public async Task<IActionResult> AddHistory(int id, [FromBody] EmployeeHistoryCreateDTO dto)
        {
            await _svc.AddHistoryAsync(id, dto);
            return CreatedAtAction(nameof(AddHistory), new { message = "History entry added." });
        }
    }
}
