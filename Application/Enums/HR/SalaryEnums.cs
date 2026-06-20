namespace ERP_Platform_API.Application.Enums.HR
{
    public enum SalaryComponentType
    {
        Earning = 1,     // Gains (s'ajoute au brut)
        Deduction = 2    // Retenues (se soustrait du brut ou du net)
    }

    public enum SalaryComponentCategory
    {
        BaseSalary = 1,
        TransportAllowance = 2,      // Indemnité de transport
        HousingAllowance = 3,        // Indemnité de logement
        MealAllowance = 4,           // Indemnité de panier
        SeniorityBonus = 5,          // Prime d'ancienneté
        PerformanceBonus = 6,        // Prime de rendement
        RepresentationAllowance = 7, // Indemnité de représentation
        RiskPremium = 8,             // Prime de risque
        FamilyAllowance = 9,         // Allocations familiales
        Other = 99
    }

    public enum CalculationMethod
    {
        FixedAmount = 1,       // Montant fixe (ex: 150 TND)
        PercentOfBase = 2,     // % du salaire de base (ex: 5%)
        PercentOfGross = 3     // % du salaire brut
    }
}
