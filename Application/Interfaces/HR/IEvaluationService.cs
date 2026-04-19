using ERP_Platform_API.Application.DTOs.HR.Evaluation;

namespace ERP_Platform_API.Application.Interfaces.HR
{
    public interface IEvaluationService
    {
        // Templates
        Task<EvaluationFormResponseDTO> CreateTemplateAsync(EvaluationTemplateCreateDTO dto);

        // Forms
        Task<EvaluationFormResponseDTO> CreateEvaluationFormAsync(EvaluationFormCreateDTO dto);
        Task<EvaluationFormResponseDTO> GetEvaluationFormByIdAsync(int id);
        Task<IEnumerable<EvaluationFormResponseDTO>> GetEvaluationsByEmployeeAsync(int employeeId);
        Task<IEnumerable<EvaluationFormResponseDTO>> GetAllEvaluationsAsync(int? year = null);

        // Workflow steps
        Task<EvaluationFormResponseDTO> SubmitSelfEvaluationAsync(int formId, int employeeId, SelfEvalSubmitDTO dto);
        Task<EvaluationFormResponseDTO> SubmitManagerEvaluationAsync(int formId, int managerId, ManagerEvalSubmitDTO dto);
        Task<EvaluationFormResponseDTO> ValidateByHRAsync(int formId, int hrId, HRValidationDTO dto);
    }
}
