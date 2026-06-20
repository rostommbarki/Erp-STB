using ERP_Platform_API.Application.Enums.HR;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Domain.Entities.HR
{
    /// <summary>
    /// Contrat de travail d'un employé.
    /// Un employé peut avoir plusieurs contrats (historique), mais un seul actif à la fois.
    /// </summary>
    [Index(nameof(Reference), IsUnique = true)]
    public class Contract : BaseEntity
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public required string Reference { get; set; }     // "CTR-2025-00042" auto-généré
        public ContractType Type { get; set; }
        public ContractStatus Status { get; set; } = ContractStatus.Active;
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }             // null pour CDI

        // Période d'essai
        public int? TrialPeriodMonths { get; set; }
        public DateTime? TrialEndDate { get; set; }

        // Rémunération liée au contrat
        public decimal BaseSalary { get; set; }
        public int? SalaryStructureId { get; set; }        // Grille salariale (primes/indemnités)
        public string? WorkSchedule { get; set; }          // ex: "Lun-Ven 08:00-17:00"
        public string? Notes { get; set; }

        // Document contractuel
        public string? DocumentPath { get; set; }          // PDF du contrat signé

        // Renouvellement — chaînage avec l'ancien contrat
        public int? PreviousContractId { get; set; }
        public Contract? PreviousContract { get; set; }

        // Navigation
        public Employee Employee { get; set; } = null!;
        public SalaryStructure? SalaryStructure { get; set; }
        public ICollection<ContractAmendment> Amendments { get; set; } = [];
    }
}
