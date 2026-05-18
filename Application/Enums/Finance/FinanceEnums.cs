namespace ERP_Platform_API.Application.Enums.Finance
{
    // Account Enums
    public enum AccountType
    {
        Asset,
        Liability,
        Equity,
        Revenue,
        Expense
    }

    public enum AccountClass
    {
        CapitalAccounts = 1,
        LongTermAssets = 2,
        InventoryAccounts = 3,
        ThirdPartyAccounts = 4,
        FinancialAccounts = 5,
        RevenueAccounts = 6,
        ExpenseAccounts = 7,
        SpecialAccounts = 8,
        AnalyticalAccounts = 9
    }

    public enum AccountNature
    {
        Debit,
        Credit
    }

    // Accounting Standars
    public enum AccountingStandard
    {
        PCG97,
        IFRS
    }

    // Budget Alerts Enums
    public enum BudgetAlertPercentage
    {
        Eighty = 80,
        NinetyFive = 95,
        Hundred = 100
    }

    public enum JournalType
    {
        Purchases, // ACHATS — achats fournisseurs
        Sales, // VENTES — factures clients
        Bank, // BANQUE — mouvements bancaires
        OD, // Opérations Diverses — écritures manuelles
        Payroll, // PAIE — écritures générées par module M2
        Cash // CAISSE — mouvements de caisse
    }

    // Journal Entry Enums
    public enum JournalEntryStatus
    {
        Draft,
        Posted,
        Archive,
        Cancelled
    }

    // Closure Enums
    public enum ClosureType { 
        Monthly, 
        Annual 
    };

    public enum ClosureStatus { 
        InProgress, 
        Completed, 
        Reopened 
    }

    public enum ReportType { 
        Bilan, 
        CompteDeResultat, 
        TableauFluxTresorerie 
    }
}