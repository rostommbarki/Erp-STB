using ERP_Platform_API.Application.DTOs.HR.Employee;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Domain.Entities;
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
            var userId = dto.EmployeeId;
            return CreatedAtAction(nameof(AddChild), new { userId }, result);
        }

        [HttpGet("all/{employeeId}")]
        public async Task<IActionResult> GetChildren(int employeeId)
        {
            var result = await _svc.GetEmployeeChildrenAsync(employeeId);
            return Ok(result);
        }

        [HttpGet("{ChildId:int}")]
        public async Task<IActionResult> GetChildById(int ChildId)
        {
            var result = await _svc.GetChildByIdAsync(ChildId);

            return Ok(result);
        }

        [HttpPut("update/{ChildId:int}")]
        public async Task<IActionResult> UpdateChild(int ChildId, [FromBody] UpdateChildDTO dto)
        {
            var result = await _svc.UpdateEmployeeChildAsync(ChildId, dto);
            return Ok(result);

        }

        [HttpDelete("delete/{ChildId:int}")]
        public async Task<IActionResult> DeleteChild(int ChildId)
        {
            var result = await _svc.DeleteEmployeeChildAsync(ChildId);
            return Ok(result);
        }
    }
}