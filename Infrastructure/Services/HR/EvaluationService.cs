using ERP_Platform_API.Application.DTOs.Common;
using ERP_Platform_API.Application.DTOs.HR.Evaluation;
using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Domain.Entities.HR;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace ERP_Platform_API.Infrastructure.Services.HR
{
    public class EvaluationService(AppDbContext db) : IEvaluationService
    {
        private readonly AppDbContext _db = db;

        public async Task<object> CreateTemplateAsync(EvaluationTemplateCreateDTO dto)
        {
            var criteriaJson = JsonSerializer.Serialize(dto.Criteria);
            var template = new EvaluationTemplate
            {
                Name = dto.Name,
                Year = dto.Year,
                CriteriaJson = criteriaJson,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.EvaluationTemplates.Add(template);
            await _db.SaveChangesAsync();

            // Return a minimal response wrapped in a form shape (template info only)
            return new
            {
                success = true,
                message = "Template created successfully",
                data = new EvaluationFormResponseDTO
                {
                    Id = template.Id,
                    TemplateId = template.Id,
                    TemplateName = template.Name,
                    EvaluationYear = template.Year,
                    CreatedAt = template.CreatedAt
                }  
            };
        }

        public async Task<PagedResult<EvaluationTemplateResponseDTO>> GetTemplatesAsync(TemplateFilterDTO filter)
        {
            var query = _db.EvaluationTemplates.AsQueryable();

            // Filter by year
            if (filter.Year.HasValue)
                query = query.Where(t => t.Year == filter.Year.Value);

            // Search by name (case‑insensitive contains)
            if (!string.IsNullOrWhiteSpace(filter.SearchName))
                query = query.Where(t => t.Name.ToLower().Contains(filter.SearchName.ToLower()));

            // Total count before pagination
            var totalCount = await query.CountAsync();

            // Order and paginate
            var templates = await query
                .OrderByDescending(t => t.Year)
                .ThenBy(t => t.Name)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            // Map to DTOs
            var items = templates.Select(t => new EvaluationTemplateResponseDTO
            {
                Id = t.Id,
                Name = t.Name,
                Year = t.Year,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt,
                Criteria = JsonSerializer.Deserialize<List<EvaluationCriterionDTO>>(t.CriteriaJson)
                        ?? new List<EvaluationCriterionDTO>()
            });

            return new PagedResult<EvaluationTemplateResponseDTO>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = filter.Page,
                PageSize = filter.PageSize
            };
        }

        public async Task<EvaluationTemplateResponseDTO> GetTemplateByIdAsync(int id)
        {
            var template = await _db.EvaluationTemplates
                    .FirstOrDefaultAsync(t => t.Id == id)
                ?? throw new KeyNotFoundException($"Template not found.");

            // success response
            return new EvaluationTemplateResponseDTO
            {
                Id = template.Id,
                Name = template.Name,
                Year = template.Year,
                CreatedAt = template.CreatedAt,
                UpdatedAt = template.UpdatedAt,
                Criteria = JsonSerializer.Deserialize<List<EvaluationCriterionDTO>>(template.CriteriaJson)
                        ?? new List<EvaluationCriterionDTO>()
            };
        }

        public async Task<object> GetTemplatesListAsync()
        {
            return await _db.EvaluationTemplates
                .OrderBy(e => e.CreatedAt)
                .ThenBy(e => e.Name)
                .Select(e => new {
                    e.Id,
                    e.Name
                })
                .ToListAsync();
        }

        public async Task<object> UpdateTemplateAsync(int templateId, EvaluationTemplateUpdateDTO dto)
        {
            var template = await _db.EvaluationTemplates
                    .FindAsync(templateId)
                ?? throw new KeyNotFoundException($"Template not found.");

            if (dto.Name != null)
                template.Name = dto.Name;

            if (dto.Year.HasValue)
                template.Year = dto.Year.Value;

            if (dto.Criteria != null)
                template.CriteriaJson = JsonSerializer.Serialize(dto.Criteria);

            template.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Template updated successfully",
                data = new EvaluationTemplateResponseDTO
                {
                    Id = template.Id,
                    Name = template.Name,
                    Year = template.Year,
                    CreatedAt = template.CreatedAt,
                    UpdatedAt = template.UpdatedAt,
                    Criteria = dto.Criteria ?? JsonSerializer.Deserialize<List<EvaluationCriterionDTO>>(template.CriteriaJson)
                }
            };
        }

        public async Task<object> DeleteTemplateAsync(int templateId)
        {
            var template = await _db.EvaluationTemplates
                    .FindAsync(templateId)
                ?? throw new KeyNotFoundException($"Template not found.");

            // Check if any evaluation forms reference this template
            bool hasForms = await _db.EvaluationForms.AnyAsync(f => f.TemplateId == templateId);
            if (hasForms)
                throw new InvalidOperationException(
                    $"Cannot delete template because it is used by one or more evaluation forms.");

            _db.EvaluationTemplates.Remove(template);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = $"Template deleted successfully."
            };
        }


        /*_________________________
        
        Evaluation Forms Methods
        ___________________________*/
        public async Task<object> CreateEvaluationFormAsync(EvaluationFormCreateDTO dto)
        {
            var alreadyExists = await _db.EvaluationForms.AnyAsync(
                f => f.EmployeeId == dto.EmployeeId 
                && f.EvaluationYear == dto.EvaluationYear
            );

            if (alreadyExists)
                throw new InvalidOperationException($"Evaluation form of this employee for year {dto.EvaluationYear} already exists.");

            var form = new EvaluationForm
            {
                TemplateId = dto.TemplateId,
                EmployeeId = dto.EmployeeId,
                EvaluatorId = dto.EvaluatorId,
                EvaluationYear = dto.EvaluationYear,
                CurrentStep = EvaluationStep.SelfEvaluation,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.EvaluationForms.Add(form);
            await _db.SaveChangesAsync();
            
            // success response
            return new
            {
                success = true,
                message = "Evaluation form created successfully",
                data = new
                {
                    form.Id
                }
            };
        }

        public async Task<object> GetEvaluationFormByIdAsync(int id)
        {
            var form = await _db.EvaluationForms
                .Include(f => f.Employee)
                    .ThenInclude(e => e.User)
                .Include(f => f.Evaluator)
                    .ThenInclude(e => e.User)
                .Include(f => f.Template)
                .FirstOrDefaultAsync(f => f.Id == id) 
                    ?? throw new KeyNotFoundException("Evaluation form not found");

            var criteria = form.Template?.CriteriaJson is { Length: > 0 } json
                ? JsonSerializer.Deserialize<List<EvaluationCriterionDTO>>(json)
                    ?? new List<EvaluationCriterionDTO>()
                : new List<EvaluationCriterionDTO>();

            var selfEvalDetails = form.SelfEvalDetailJson is { Length: > 0 } selfJson
                ? JsonSerializer.Deserialize<List<EvaluationScoreDTO>>(selfJson)
                    ?? new List<EvaluationScoreDTO>()
                : new List<EvaluationScoreDTO>();

            var managerEvalDetails = form.ManagerEvalDetailJson is { Length: > 0 } managerJson
                ? JsonSerializer.Deserialize<List<EvaluationScoreDTO>>(managerJson)
                    ?? new List<EvaluationScoreDTO>()
                : new List<EvaluationScoreDTO>();

            // success response
            return new
            {
                Id = form.Id,
                EmployeeId = form.EmployeeId,
                EmployeeName = form.Employee != null
                    ? $"{form.Employee.User.FirstName} {form.Employee.User.LastName}"
                    : string.Empty,

                EvaluatorId = form.EvaluatorId,
                EvaluatorName = form.Evaluator != null
                    ? $"{form.Evaluator.User.FirstName} {form.Evaluator.User.LastName}"
                    : string.Empty,

                TemplateId = form.TemplateId,
                TemplateName = form.Template?.Name ?? string.Empty,
                
                EvaluationYear = form.EvaluationYear,
                CurrentStep = form.CurrentStep.ToString(),

                SelfEvalScore = form.SelfEvalScore,
                SelfEvalComments = form.SelfEvalComments,
                SelfEvalSubmittedAt = form.SelfEvalSubmittedAt,
                SelfEvalDetailJson = selfEvalDetails,

                ManagerScore = form.ManagerScore,
                ManagerComments = form.ManagerComments,
                ManagerEvalSubmittedAt = form.ManagerEvalSubmittedAt,
                ManagerEvalDetailJson = managerEvalDetails,

                HRValidatedScore = form.HRValidatedScore,
                HRComments = form.HRComments,
                HRValidatedAt = form.HRValidatedAt,

                CreatedAt = form.CreatedAt,
                Criteria = criteria
            };
        }

        public async Task<IEnumerable<EvaluationFormResponseDTO>> GetEvaluationsByEmployeeAsync(int employeeId)
        {
            var forms = await _db.EvaluationForms
                .Include(f => f.Template)
                .Include(f => f.Employee)
                    .ThenInclude(e => e.User)
                .Where(f => f.EmployeeId == employeeId || f.EvaluatorId == employeeId)
                .OrderByDescending(f => f.EvaluationYear)
                .ToListAsync();

            return forms.Select(MapFormToDTO);
        }

        public async Task<PagedResult<EvaluationFormResponseDTO>> GetAllEvaluationsAsync(EvaluationFilterDTO filter)
        {
            var query = _db.EvaluationForms
                .Include(f => f.Template)
                .Include(f => f.Employee)
                    .ThenInclude(e => e.User)
                .Include(f => f.Evaluator)
                .Include(f => f.Evaluator.User)
                .AsQueryable();

            // Apply year filter
            if (filter.Year.HasValue)
                query = query.Where(f => f.EvaluationYear == filter.Year.Value);

            // Total count before pagination
            var totalCount = await query.CountAsync();

            // Order and paginate
            var forms = await query
                .OrderByDescending(f => f.EvaluationYear)
                .ThenBy(f => f.Employee.User.LastName) // optional secondary sort
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            // Map to DTOs
            var items = forms.Select(MapFormToDTO);

            // success response
            return new PagedResult<EvaluationFormResponseDTO>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = filter.Page,
                PageSize = filter.PageSize
            };
        }

        public async Task<object> DeleteEvaluationFormAsync(int id)
        {
            var form = await _db.EvaluationForms.FindAsync(id) ??
                throw new KeyNotFoundException($"Evaluation form not found.");

            _db.EvaluationForms.Remove(form);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Evaluation form deleted successfully"
            };
        }

        public async Task<object> SubmitSelfEvaluationAsync(int formId, int employeeId, SelfEvalSubmitDTO dto)
        {
            var form = await _db.EvaluationForms.FindAsync(formId)
                ?? throw new KeyNotFoundException("Evaluation form not found.");

            if (form.EmployeeId != employeeId)
                throw new UnauthorizedAccessException("You can only submit your own self-evaluation.");

            if (form.CurrentStep != EvaluationStep.SelfEvaluation)
                throw new InvalidOperationException("Self-evaluation already submitted.");

            var avgScore = dto.Scores.Count > 0 ? dto.Scores.Average(s => s.Score) : 0;
            form.SelfEvalScore = Math.Round(avgScore, 2);
            form.SelfEvalComments = dto.Comments;
            form.SelfEvalDetailJson = JsonSerializer.Serialize(dto.Scores);
            form.SelfEvalSubmittedAt = DateTime.UtcNow;
            form.CurrentStep = EvaluationStep.ManagerEvaluation;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                messasge = "Self evaluation submitted successfully",
                data = new
                {
                    form.Id
                }
            };
        }

        public async Task<object> SubmitManagerEvaluationAsync(int formId, int managerId, ManagerEvalSubmitDTO dto)
        {
            var form = await _db.EvaluationForms.FindAsync(formId)
                ?? throw new KeyNotFoundException("Evaluation form not found.");

            if (form.CurrentStep != EvaluationStep.ManagerEvaluation)
                throw new InvalidOperationException("Not ready for manager evaluation.");

            var avgScore = dto.Scores.Count > 0 ? dto.Scores.Average(s => s.Score) : 0;
            form.ManagerScore = Math.Round(avgScore, 2);

            form.ManagerComments = dto.Comments;
            form.ManagerEvalDetailJson = JsonSerializer.Serialize(dto.Scores);
            form.ManagerEvalSubmittedAt = DateTime.UtcNow;
            form.EvaluatorId = managerId;
            form.CurrentStep = EvaluationStep.HRValidation;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                messasge = "Evaluation submitted successfully",
                data = new
                {
                    form.Id
                }
            };
        }

        public async Task<object> ValidateByHRAsync(int formId, int hrId, HRValidationDTO dto)
        {
            var form = await _db.EvaluationForms.FindAsync(formId)
                ?? throw new KeyNotFoundException("Evaluation form not found.");

            if (form.CurrentStep != EvaluationStep.HRValidation)
                throw new InvalidOperationException("Not ready for HR validation.");

            form.HRValidatedScore = dto.FinalScore;
            form.HRComments = dto.Comments;
            form.HRValidatedAt = DateTime.UtcNow;
            form.HRValidatorId = hrId;
            form.CurrentStep = EvaluationStep.Completed;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                messasge = "Evaluation submitted successfully",
                data = new
                {
                    form.Id
                }
            };
        }

        public async Task<object> UpdateSelfEvaluationAsync(
            int evaluationFormId,
            int employeeId,
            UpdateSelfEvaluationDto dto)
        {
            var form = await _db.EvaluationForms.FindAsync(evaluationFormId)
                ?? throw new KeyNotFoundException("Evaluation form not found.");

            // Only the employee who owns the form can update
            if (form.EmployeeId != employeeId)
                throw new UnauthorizedAccessException("You are not authorized to update this evaluation.");

            // Only allowed while the form is in SelfEvaluation step
            if (form.ManagerEvalSubmittedAt != null && form.ManagerEvalDetailJson != null && form.ManagerScore != null)
                throw new InvalidOperationException("Self-evaluation can only be updated during the self-evaluation phase.");

            // Apply the updates
            var avgScore = dto.Scores.Count > 0 ? dto.Scores.Average(s => s.Score) : 0;
            form.SelfEvalScore = Math.Round(avgScore, 2);

            form.SelfEvalDetailJson = JsonSerializer.Serialize(dto.Scores);
            form.SelfEvalComments = dto.Comments?.Trim();

            form.SelfEvalSubmittedAt = DateTime.UtcNow; // mark as submitted

            await _db.SaveChangesAsync();

            // success response
            return new
            {
              success = true,
              message = "Evaluation updated successfully",
              data = new
              {
                  form.Id
              }  
            };
        }

        public async Task<object> UpdateManagerEvaluationAsync(
            int evaluationFormId,
            int evaluatorId,
            UpdateManagerEvaluationDto dto)
        {
            var form = await _db.EvaluationForms.FindAsync(evaluationFormId) 
                ?? throw new KeyNotFoundException("Evaluation form not found.");

            // Only the assigned evaluator can update
            if (form.EvaluatorId != evaluatorId)
                throw new UnauthorizedAccessException("You are not the assigned evaluator for this form.");

            // The employee must have already submitted (step = ManagerEvaluation)
            // and HR must not have validated yet (step < HRValidation)
            if (form.HRValidatedAt != null && form.HRValidatedScore != null)
                throw new InvalidOperationException(
                    "Manager evaluation can only be updated when the form is in the Manager Evaluation phase."
                );

            var avgScore = dto.Scores.Count > 0 ? dto.Scores.Average(s => s.Score) : 0;
            form.ManagerScore = Math.Round(avgScore, 2);

            form.ManagerEvalDetailJson = JsonSerializer.Serialize(dto.Scores);
            form.ManagerComments = dto.Comments?.Trim();

            form.ManagerEvalSubmittedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
              success = true,
              message = "Evaluation updated successfully",
              data = new
              {
                  form.Id
              }  
            };
        }

        // Helpers
        private static EvaluationFormResponseDTO MapFormToDTO(EvaluationForm f) => new()
        {
            Id = f.Id,
            EmployeeId = f.EmployeeId,
            EmployeeName = f.Employee != null ? $"{f.Employee.User.FirstName} {f.Employee.User.LastName}" : string.Empty,
            EvaluatorId = f.EvaluatorId ?? null,
            EvaluatorName = f.Evaluator != null ? $"{f.Evaluator.User.FirstName} {f.Evaluator.User.LastName}" : string.Empty,
            TemplateId = f.TemplateId,
            TemplateName = f.Template?.Name ?? string.Empty,
            EvaluationYear = f.EvaluationYear,
            CurrentStep = f.CurrentStep.ToString(),
            SelfEvalScore = f.SelfEvalScore,
            ManagerScore = f.ManagerScore,
            HRValidatedScore = f.HRValidatedScore,
            SelfEvalComments = f.SelfEvalComments,
            ManagerComments = f.ManagerComments,
            HRComments = f.HRComments,
            SelfEvalSubmittedAt = f.SelfEvalSubmittedAt,
            ManagerEvalSubmittedAt = f.ManagerEvalSubmittedAt,
            HRValidatedAt = f.HRValidatedAt,
            CreatedAt = f.CreatedAt
        };
    }
}
