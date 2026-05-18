using ERP_Platform_API.Application.DTOs.Finance;

namespace ERP_Platform_API.Application.Interfaces.Finance
{
    public interface IGrandLivreService
    {
        // All movements for a single account with running balance
        Task<object> GetAccountLedgerAsync(AccountLedgerFilterDTO filter);

        // All accounts with their total debit, credit, and net balance
        Task<object> GetBalanceGeneraleAsync(BalanceGeneraleFilterDTO filter);

        // Open (unmatched) lines grouped by age buckets
        Task<object> GetBalanceAgeeAsync(BalanceAgeeFilterDTO filter);
    }
}