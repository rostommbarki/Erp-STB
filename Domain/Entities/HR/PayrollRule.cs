using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Domain.Entities;

namespace ERP_Platform_API.Domain.Entities.HR
{
    public class PayrollRule : BaseEntity
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;              // "CNSS_EMPLOYEE", "IRPP_TRANCHE_1", etc.
        public string Name { get; set; } = string.Empty;              // "CNSS Part Salariale"
        public PayrollRuleCategory Category { get; set; }
        public decimal Value { get; set; }            // Taux ou montant
        public decimal? MinThreshold { get; set; }    // Seuil minimum (ex: 0 TND pour IRPP tranche 1)
        public decimal? MaxThreshold { get; set; }    // Seuil maximum (ex: 5000 TND)
        public decimal? Ceiling { get; set; }         // Plafond (ex: 6000 TND CNSS)
        public DateTime EffectiveFrom { get; set; }   // Date d'entrée en vigueur
        public DateTime? EffectiveTo { get; set; }    // null = toujours actif
        public bool IsActive { get; set; } = true;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
    }
}
