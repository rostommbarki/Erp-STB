using ERP_Platform_API.Application.DTOs.HR.Employee;
using ERP_Platform_API.Application.Interfaces.HR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Controllers.HR.Employee
{
    [Route("api/employee/child")]
    [ApiController]
    [Authorize]
    public class EmployeeChildController(IEmployeeChildService employeeChildService) : ControllerBase
    {
        private readonly IEmployeeChildService _svc = employeeChildService;

        [HttpPost("create")]
        public async Task<IActionResult> AddChild([FromBody] AddChildrenDTO dto)
        {
            var result = await _svc.AddEmployeeChildrenAsync(dto);
            var userId = dto.UserId;
            return CreatedAtAction(nameof(GetChildren), new { userId }, result);
        }

        [HttpGet("all/{userId}")]
        public async Task<IActionResult> GetChildren(int userId)
        {
            var result = await _svc.GetEmployeeChildrenAsync(userId);
            return Ok(result);
        }

        [HttpPut("update/{ChildId:int}")]
        public async Task<IActionResult> UpdateChild(int ChildId, [FromBody] UpdateChildDTO dto)
        {
            var result = await _svc.UpdateEmployeeChildAsync(ChildId, dto);
            return Ok(result);

        }
    }
}