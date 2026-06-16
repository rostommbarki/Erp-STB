using ERP_Platform_API.Application.DTOs.Common;
using ERP_Platform_API.Application.DTOs.HR.Evaluation;

namespace ERP_Platform_API.Application.Interfaces.HR
{
    public interface IEvaluationService
    {
        // Templates
        Task<object> CreateTemplateAsync(EvaluationTemplateCreateDTO dto);
        Task<PagedResult<EvaluationTemplateResponseDTO>> GetTemplatesAsync(TemplateFilterDTO filter);
        Task<EvaluationTemplateResponseDTO> GetTemplateByIdAsync(int id);
        Task<object> GetTemplatesListAsync();
        Task<object> UpdateTemplateAsync(int templateId, EvaluationTemplateUpdateDTO dto);
        Task<object> DeleteTemplateAsync(int templateId);

        // Forms
        Task<object> CreateEvaluationFormAsync(EvaluationFormCreateDTO dto);
        Task<object> GetEvaluationFormByIdAsync(int id);
        Task<IEnumerable<EvaluationFormResponseDTO>> GetEvaluationsByEmployeeAsync(int employeeId);
        Task<PagedResult<EvaluationFormResponseDTO>> GetAllEvaluationsAsync(EvaluationFilterDTO filter);
        Task<object> DeleteEvaluationFormAsync(int id);

        // Workflow steps
        Task<object> SubmitSelfEvaluationAsync(int formId, int employeeId, SelfEvalSubmitDTO dto);
        Task<object> SubmitManagerEvaluationAsync(int formId, int managerId, ManagerEvalSubmitDTO dto);
        Task<object> ValidateByHRAsync(int formId, int hrId, HRValidationDTO dto);

        Task<object> UpdateSelfEvaluationAsync(int evaluationFormId, int employeeId, UpdateSelfEvaluationDto dto);
        Task<object> UpdateManagerEvaluationAsync(int evaluationFormId, int evaluatorId, UpdateManagerEvaluationDto dto);
    }
}
