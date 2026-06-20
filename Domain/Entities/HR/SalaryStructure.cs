using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Domain.Entities.HR
{
    /// <summary>
    /// Une grille/structure salariale qui regroupe plusieurs composants (primes, indemnités).
    /// </summary>
    public class SalaryStructure : BaseEntity
    {
        public int Id { get; set; }
        public required string Name { get; set; }             // "Grille Cadre Supérieur"
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
        
        // Navigation
        public ICollection<SalaryComponent> Components { get; set; } = [];
        public ICollection<Contract> Contracts { get; set; } = [];
    }
}
