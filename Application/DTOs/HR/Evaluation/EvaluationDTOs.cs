namespace ERP_Platform_API.Application.DTOs.HR.Evaluation
{
    public class EvaluationTemplateCreateDTO
    {
        public required string Name { get; set; }
        public int Year { get; set; }
        public required List<EvaluationCriterionDTO> Criteria { get; set; }
    }

    public class TemplateFilterDTO
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int? Year { get; set; }
        public string? SearchName { get; set; }
    }

    public class EvaluationCriterionDTO
    {
        public required string Name { get; set; }
        public int Weight { get; set; }  // percentage, total must = 100
    }

    public class EvaluationFormCreateDTO
    {
        public int TemplateId { get; set; }
        public int EmployeeId { get; set; }
        public int? EvaluatorId { get; set; }
        public int EvaluationYear { get; set; }
    }

    public class EvaluationFilterDTO
    {
        public int? Year { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    public class EvaluationTemplateUpdateDTO
    {
        public string? Name { get; set; }
        public int? Year { get; set; }
        public List<EvaluationCriterionDTO>? Criteria { get; set; }
    }

    public class EvaluationTemplateResponseDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Year { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public List<EvaluationCriterionDTO> Criteria { get; set; } = new();
    }


    /*____________________

        EVALUATION FORMS
      _____________________ */
    public class SelfEvalSubmitDTO
    {
        public required List<EvaluationScoreDTO> Scores { get; set; }
        public string? Comments { get; set; }
    }

    public class ManagerEvalSubmitDTO
    {
        public required List<EvaluationScoreDTO> Scores { get; set; }
        public string? Comments { get; set; }
    }

    public class HRValidationDTO
    {
        public decimal FinalScore { get; set; }
        public string? Comments { get; set; }
    }

    public class EvaluationScoreDTO
    {
        public required string CriterionName { get; set; }
        public decimal Score { get; set; }  // 0–100
    }

    public class UpdateSelfEvaluationDto
    {
        public required List<EvaluationScoreDTO> Scores { get; set; }
        public string? Comments { get; set; }
    }

    public class UpdateManagerEvaluationDto
    {
        public required List<EvaluationScoreDTO> Scores { get; set; }
        public string? Comments { get; set; }
    }

    public class EvaluationFormResponseDTO
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public int? EvaluatorId { get; set; }
        public string? EvaluatorName { get; set; } = string.Empty;
        public int TemplateId { get; set; }
        public string TemplateName { get; set; } = string.Empty;
        public int EvaluationYear { get; set; }
        public string CurrentStep { get; set; } = string.Empty;
        public decimal? SelfEvalScore { get; set; }
        public decimal? ManagerScore { get; set; }
        public decimal? HRValidatedScore { get; set; }
        public string? SelfEvalComments { get; set; }
        public string? ManagerComments { get; set; }
        public string? HRComments { get; set; }
        public List<EvaluationCriterionDTO>? Criteria { get; set; } = [];
        public DateTime? SelfEvalSubmittedAt { get; set; }
        public DateTime? ManagerEvalSubmittedAt { get; set; }
        public DateTime? HRValidatedAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
