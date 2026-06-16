using ERP_Platform_API.Application.DTOs.Common;
using ERP_Platform_API.Application.DTOs.HR.Evaluation;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ERP_Platform_API.API.Controllers.HR
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class EvaluationsController(IEvaluationService evaluationService, AppDbContext db) : ControllerBase
    {
        private readonly IEvaluationService _svc = evaluationService;
        private readonly AppDbContext _db = db;

        /// <summary>Create an evaluation template with configurable criteria</summary>
        // [Authorize(Roles = "Admin")]
        [HttpPost("templates")]
        public async Task<IActionResult> CreateTemplate([FromBody] EvaluationTemplateCreateDTO dto)
        {
            var result = await _svc.CreateTemplateAsync(dto);

            return Created("", result);
        }


        [HttpGet("templates")]
        public async Task<ActionResult<PagedResult<EvaluationTemplateResponseDTO>>> GetTemplates(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] int? year = null,
            [FromQuery] string? search = null)
        {
            var filter = new TemplateFilterDTO
            {
                Page = page,
                PageSize = pageSize,
                Year = year,
                SearchName = search
            };

            var result = await _svc.GetTemplatesAsync(filter);

            return Ok(result);
        }

        [HttpGet("templates/{templateId:int}")]
        public async Task<IActionResult> GetTemplateById(int templateId)
        {
            var result = await _svc.GetTemplateByIdAsync(templateId);

            return Ok(result);
        }

        [HttpGet("templates/select")]
        public async Task<IActionResult> GetTemplateList()
        {
            var result = await _svc.GetTemplatesListAsync();

            return Ok(result);
        }

        [HttpPut("templates/{templateId:int}")]
        public async Task<IActionResult> UpdateTemplate(int templateId, [FromBody] EvaluationTemplateUpdateDTO dto)
        {
            var result = await _svc.UpdateTemplateAsync(templateId, dto);

            return Ok(result);
        }

        [HttpDelete("templates/{templateId:int}")]
        public async Task<IActionResult> DeleteTemplate(int templateId)
        {
            var result = await _svc.DeleteTemplateAsync(templateId);

            return Ok(result);
        }



        /*_________________________
        
        Evaluation Forms Endpoints
        ___________________________*/
        /// <summary>Create an evaluation form for an employee (for the current year)</summary>
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] EvaluationFormCreateDTO dto)
        {
            var result = await _svc.CreateEvaluationFormAsync(dto);

            return Created("", result);
        }

        /// <summary>Get evaluation form by ID</summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
            => Ok(await _svc.GetEvaluationFormByIdAsync(id));

        /// <summary>Get all evaluations (HR view) — optionally filtered by year</summary>
        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] int? year = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            var filter = new EvaluationFilterDTO
            {
                Page = page,
                PageSize = pageSize,
                Year = year,
            };

            var result = await _svc.GetAllEvaluationsAsync(filter);

            return Ok(result);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _svc.DeleteEvaluationFormAsync(id);

            return Ok(result);
        }

        /// <summary>Get evaluation history for an employee</summary>
        [HttpGet("employee/me")]
        public async Task<IActionResult> GetByEmployee()
        {
            var employeeId = await GetActorId();
            var result = await _svc.GetEvaluationsByEmployeeAsync(employeeId);   

            return Ok(result);         
        }

        /// <summary>Employee submits self-evaluation (Step 1)</summary>
        [HttpPost("{id:int}/self-eval")]
        public async Task<IActionResult> SubmitSelfEval(int id, [FromBody] SelfEvalSubmitDTO dto)
        {
            var employeeId = await GetActorId();
            var result = await _svc.SubmitSelfEvaluationAsync(id, employeeId, dto);

            return Ok(result);
        }

        /// <summary>Manager submits evaluation (Step 2)</summary>
        [HttpPost("{id:int}/manager-eval")]
        public async Task<IActionResult> SubmitManagerEval(int id, [FromBody] ManagerEvalSubmitDTO dto)
        {
            var managerId = await GetActorId();
            var result = await _svc.SubmitManagerEvaluationAsync(id, managerId, dto);

            return Ok(result);
        }

        /// <summary>HR Director validates and sets final score (Step 3)</summary>
        [HttpPost("{id:int}/hr-validate")]
        public async Task<IActionResult> HRValidate(int id, [FromBody] HRValidationDTO dto)
        {
            var hrId = await GetActorId();
            var result = await _svc.ValidateByHRAsync(id, hrId, dto);

            return Ok(result);
        }

        // Update the Self-evaluation form
        [HttpPut("{formId:int}/self-eval/edit")]
        public async Task<IActionResult> UpdateSelfEvaluation(int formId, [FromBody] UpdateSelfEvaluationDto dto)
        {
            var employeeId = await GetActorId();
            var result = await _svc.UpdateSelfEvaluationAsync(formId, employeeId, dto);

            return Ok(result);
        }

        // Update the Manager evaluation form
        [HttpPut("{formId:int}/manager-eval/edit")]
        public async Task<IActionResult> UpdateManagerEvaluation(int formId, [FromBody] UpdateManagerEvaluationDto dto)
        {
            var managerId = await GetActorId();
            var result = await _svc.UpdateManagerEvaluationAsync(formId, managerId, dto);

            return Ok(result);
        }

        private async Task<int> GetActorId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdClaim, out var userId))
                throw new UnauthorizedAccessException("Invalid token.");

            var employee = await _db.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == userId)
                    ?? throw new UnauthorizedAccessException("Employee profile not found.");

            return employee.Id;
        }
    }
}
