using ERP_Platform_API.Application.DTOs.HR.Payroll;
using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Application.Interfaces.HR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Controllers.HR
{
    [Route("api/hr/payroll-rules")]
    [ApiController]
    [Authorize] // Should be restricted to HR/Admin roles eventually
    public class PayrollRulesController(IPayrollRuleService payrollRuleService) : ControllerBase
    {
        private readonly IPayrollRuleService _payrollRuleService = payrollRuleService;

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var result = await _payrollRuleService.GetAllAsync();
            return Ok(new { data = result });
        }

        [HttpGet("category/{category}")]
        public async Task<IActionResult> GetByCategory(PayrollRuleCategory category)
        {
            var result = await _payrollRuleService.GetByCategoryAsync(category);
            return Ok(new { data = result });
        }

        [HttpGet("code/{code}")]
        public async Task<IActionResult> GetByCode(string code)
        {
            var result = await _payrollRuleService.GetByCodeAsync(code);
            return Ok(new { data = result });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdatePayrollRuleDTO dto)
        {
            var result = await _payrollRuleService.UpdateRuleAsync(id, dto);
            return Ok(result);
        }
    }
}
