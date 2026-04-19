namespace ERP_Platform_API.Domain.Entities.HR
{
    public class EvaluationTemplate : BaseEntity
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public int Year { get; set; }

        /// <summary>JSON-stored list of criteria, e.g. [{"name":"Productivity","weight":30}, ...]</summary>
        public required string CriteriaJson { get; set; }

        // Navigation
        public ICollection<EvaluationForm> EvaluationForms { get; set; } = [];
    }
}
