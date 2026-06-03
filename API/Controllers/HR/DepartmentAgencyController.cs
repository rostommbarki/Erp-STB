using ERP_Platform_API.Application.DTOs.HR.Department;
using ERP_Platform_API.Application.DTOs.HR.Agency;
using ERP_Platform_API.Application.Interfaces.HR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Controllers.HR
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DepartmentsController(IDepartmentService departmentService) : ControllerBase
    {
        private readonly IDepartmentService _svc = departmentService;

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] DepartmentQueryParams query) {
            var result = await _svc.GetAllAsync(query);

            return Ok(result);
        }

        // Get all Departments (no pagination or filters, mainly used for select dropdowns)
        [HttpGet("all")]
        public async Task<IActionResult> ListAllDepartments()
        {
            var result = await _svc.GetDepartmentsListAsync();

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id) => Ok(await _svc.GetByIdAsync(id));

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] DepartmentCreateDTO dto)
        {
            var result = await _svc.CreateAsync(dto);
            
            return Created("", result);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] DepartmentUpdateDTO dto){
            var result = await _svc.UpdateAsync(id, dto);

            return Ok(result);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _svc.DeleteAsync(id);
            return Ok(result);
        }
    }

    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AgenciesController(IAgencyService agencyService) : ControllerBase
    {
        private readonly IAgencyService _svc = agencyService;

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] AgencyQueryParams query)
        {
            var result = await _svc.GetAllAsync(query);

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id) => Ok(await _svc.GetByIdAsync(id));

        // Get all Agencies (no pagination or filters, mainly used for select dropdowns)
        [HttpGet("all")]
        public async Task<IActionResult> ListAllAgencies()
        {
            var result = await _svc.GetAgenciesListAsync();

            return Ok(result);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> CreateAgency([FromBody] AgencyCreateDTO dto)
        {
            var result = await _svc.CreateAsync(dto);

            return Created("", result);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] AgencyUpdateDTO dto)
        {
            var result = await _svc.UpdateAsync(id, dto);

            return Ok(result);
        }


        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _svc.DeleteAsync(id);
            
            return Ok(result);
        }
    }
}
