using ERP_Platform_API.Application.Enums.HR;

namespace ERP_Platform_API.Domain.Entities.HR
{
    /// <summary>
    /// Avenant à un contrat — trace chaque modification contractuelle.
    /// </summary>
    public class ContractAmendment : BaseEntity
    {
        public int Id { get; set; }
        public int ContractId { get; set; }
        public required string Reference { get; set; }     // "AVN-2025-00001"
        public required string Description { get; set; }   // Objet de l'avenant
        public AmendmentType Type { get; set; }
        public string? PreviousValue { get; set; }
        public string? NewValue { get; set; }
        public DateTime EffectiveDate { get; set; }
        public string? DocumentPath { get; set; }          // PDF de l'avenant signé

        // Navigation
        public Contract Contract { get; set; } = null!;
    }
}
