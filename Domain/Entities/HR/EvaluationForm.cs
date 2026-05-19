using ERP_Platform_API.Application.Enums.HR;

namespace ERP_Platform_API.Domain.Entities.HR
{
    public class EvaluationForm : BaseEntity
    {
        public int Id { get; set; }
        public int TemplateId { get; set; }
        public int EmployeeId { get; set; }
        public int? EvaluatorId { get; set; } // Manager who evaluates
        public int? HRValidatorId { get; set; } // HR who validates
        public int EvaluationYear { get; set; }

        public EvaluationStep CurrentStep { get; set; } = EvaluationStep.SelfEvaluation;

        // Scores (0–100)
        public decimal? SelfEvalScore { get; set; }
        public decimal? ManagerScore { get; set; }
        public decimal? HRValidatedScore { get; set; }

        // Comments per step
        public string? SelfEvalComments { get; set; }
        public string? ManagerComments { get; set; }
        public string? HRComments { get; set; }

        // Score details stored as JSON per step: [{"criterion":"Productivity","score":85}, ...]
        public string? SelfEvalDetailJson { get; set; }
        public string? ManagerEvalDetailJson { get; set; }

        // Timestamps
        public DateTime? SelfEvalSubmittedAt { get; set; }
        public DateTime? ManagerEvalSubmittedAt { get; set; }
        public DateTime? HRValidatedAt { get; set; }

        // Navigation
        public EvaluationTemplate Template { get; set; } = null!;
        public Employee Employee { get; set; } = null!;
        public Employee? Evaluator { get; set; }
        public Employee? HRValidator { get; set; }
    }
}
