using ERP_Platform_API.Application.DTOs.HR.Employee;
using ERP_Platform_API.Application.Interfaces.HR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Controllers.HR.Employee
{
    [Route("api/employee/cnss")]
    [ApiController]
    [Authorize]
    public class CnssController(ICnssService cnssService) : ControllerBase
    {
        private readonly ICnssService _svc = cnssService;

        // Add CNSS details to an existing employee
        [HttpPost("add")]
        public async Task<IActionResult> AddCnssDetails([FromBody] AddCnssDetailsDTO dto)
        {
            var result = await _svc.AddCnssDetailsAsync(dto);
            return CreatedAtAction(nameof(AddCnssDetails), result);
        }

        [HttpPut("{CnssId:int}")]
        public async Task<IActionResult> UpdateCnssDetails(int CnssId, [FromBody] UpdateCnssDetailsDTO dto)
        {
            var result = await _svc.UpdateCnssDetailsAsync(CnssId, dto);
            return Ok(result);
        }

        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> DeleteCnssDetails(int id)
        {
            var result = await _svc.DeleteCnssDetailsAsync(id);
            return Ok(result);
        }
    }
}