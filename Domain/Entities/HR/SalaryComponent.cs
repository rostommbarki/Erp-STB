using ERP_Platform_API.Application.Enums.HR;

namespace ERP_Platform_API.Domain.Entities.HR
{
    /// <summary>
    /// Un élément spécifique de la paie appartenant à une structure salariale.
    /// Ex: Prime de rendement, Indemnité de transport.
    /// </summary>
    public class SalaryComponent : BaseEntity
    {
        public int Id { get; set; }
        public int SalaryStructureId { get; set; }
        
        public required string Name { get; set; }              // "Prime de rendement"
        public SalaryComponentType Type { get; set; }          // Earning ou Deduction
        public SalaryComponentCategory Category { get; set; }
        
        public CalculationMethod Method { get; set; }          // FixedAmount, PercentOfBase, PercentOfGross
        public decimal Amount { get; set; }                    // Montant fixe ou pourcentage (ex: 5.0 pour 5%)
        
        // Paramétrage pour les impôts et cotisations
        public bool IsTaxable { get; set; } = true;            // Soumis à IRPP ?
        public bool IsSubjectToCnss { get; set; } = true;      // Soumis à CNSS ?
        
        public int DisplayOrder { get; set; }
        
        // Navigation
        public SalaryStructure SalaryStructure { get; set; } = null!;
    }
}
