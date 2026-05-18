namespace ERP_Platform_API.Application.DTOs.Finance
{
    // Account Ledger Filter
    public class AccountLedgerFilterDTO
    {
        public int AccountId { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public bool IncludeUnposted { get; set; } = false;  // default: posted only
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }

    // Balance Générale Filter
    public class BalanceGeneraleFilterDTO
    {
        public int? AccountPlanId { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public bool ActiveOnly { get; set; } = true;

        // Filter by account class (1-9 for PCG 97)
        public int? Class { get; set; }
    }

    // Balance Âgée Filter
    public class BalanceAgeeFilterDTO
    {
        public int? AccountPlanId { get; set; }
        public DateTime AsOfDate { get; set; } = DateTime.UtcNow;

        // Typically used for receivables (class 4) or payables
        public int? Class { get; set; }
    }
}