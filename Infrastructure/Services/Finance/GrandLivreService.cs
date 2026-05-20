using ERP_Platform_API.Application.DTOs.Finance;
using ERP_Platform_API.Application.Enums.Finance;
using ERP_Platform_API.Application.Interfaces.Finance;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.Finance
{
    public class GrandLivreService(AppDbContext db) : IGrandLivreService
    {
        private readonly AppDbContext _db = db;

        // Account Ledger
        public async Task<object> GetAccountLedgerAsync(AccountLedgerFilterDTO filter)
        {
            // Verify account exists
            var account = await _db.Accounts
                .AsNoTracking()
                .Where(a => a.Id == filter.AccountId)
                .Select(a => new
                {
                    a.Id,
                    a.Code,
                    a.Label,
                    Nature = a.Nature.ToString(),
                    Type = a.Type.ToString()
                })
                .FirstOrDefaultAsync()
                    ?? throw new KeyNotFoundException("Account not found.");

            // Build base query
            var query = _db.JournalEntryLines
                .AsNoTracking()
                .Where(l => l.AccountId == filter.AccountId);
            
            // normalize all incoming filter dates to UTC before using them in EF queries to avoid
            // filtering errors
            var dateFrom = filter.DateFrom.HasValue
                ? DateTime.SpecifyKind(filter.DateFrom.Value, DateTimeKind.Utc)
                : (DateTime?)null;

            var dateTo = filter.DateTo.HasValue
                ? DateTime.SpecifyKind(filter.DateTo.Value, DateTimeKind.Utc)
                : (DateTime?)null;

            // Status filter
            if (!filter.IncludeUnposted)
                query = query.Where(l => l.JournalEntry.Status == JournalEntryStatus.Posted);

            // Date filters
            if (filter.DateFrom.HasValue)
                query = query.Where(l => l.JournalEntry.EntryDate >= dateFrom.Value);

            if (filter.DateTo.HasValue)
                query = query.Where(l => l.JournalEntry.EntryDate <= dateTo.Value);

            // Total count for pagination
            var totalCount = await query.CountAsync();

            // Fetch page of lines ordered by date
            var lines = await query
                .OrderBy(l => l.JournalEntry.EntryDate)
                .ThenBy(l => l.JournalEntry.Reference)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(l => new
                {
                    l.Id,
                    l.JournalEntryId,
                    EntryReference = l.JournalEntry.Reference,
                    EntryDate = l.JournalEntry.EntryDate,
                    JournalType = l.JournalEntry.JournalType.ToString(),
                    EntryStatus = l.JournalEntry.Status.ToString(),
                    l.Description,
                    l.Debit,
                    l.Credit,
                    IsMatched = l.MatchingId != null,
                    MatchingCode = l.Matching != null ? l.Matching.MatchingCode : null
                })
                .ToListAsync();

            // Compute running balance (solde progressif) in memory after fetch
            // Running balance needs all prior lines — fetch totals before current page
            var priorTotals = await _db.JournalEntryLines
                .AsNoTracking()
                .Where(l =>
                    l.AccountId == filter.AccountId &&
                    (filter.IncludeUnposted || l.JournalEntry.Status == JournalEntryStatus.Posted) &&
                    (filter.DateFrom == null || l.JournalEntry.EntryDate >= dateFrom.Value))
                .OrderBy(l => l.JournalEntry.EntryDate)
                .ThenBy(l => l.JournalEntry.Reference)
                .Take((filter.Page - 1) * filter.PageSize) // lines before this page
                .Select(l => new { l.Debit, l.Credit })
                .ToListAsync();

            var runningBalance = priorTotals.Sum(l => l.Debit) - priorTotals.Sum(l => l.Credit);

            // Build lines with running balance
            var linesWithBalance = lines.Select(l =>
            {
                runningBalance += l.Debit - l.Credit;
                return new
                {
                    l.Id,
                    l.JournalEntryId,
                    l.EntryReference,
                    l.EntryDate,
                    l.JournalType,
                    l.EntryStatus,
                    l.Description,
                    l.Debit,
                    l.Credit,
                    RunningBalance = runningBalance,
                    l.IsMatched,
                    l.MatchingCode
                };
            }).ToList();

            // Account totals across ALL filtered lines (not just this page)
            var totals = await query
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    TotalDebit = g.Sum(l => l.Debit),
                    TotalCredit = g.Sum(l => l.Credit)
                })
                .FirstOrDefaultAsync();

            var totalDebit = totals?.TotalDebit ?? 0;
            var totalCredit = totals?.TotalCredit ?? 0;

            // success response
            return new
            {
                success = true,
                account,
                summary = new
                {
                    TotalDebit = totalDebit,
                    TotalCredit = totalCredit,
                    NetBalance = totalDebit - totalCredit,
                    // Solde débiteur or créditeur
                    SoldeDebiteur = totalDebit > totalCredit ? totalDebit - totalCredit : 0,
                    SoldeCrediteur = totalCredit > totalDebit ? totalCredit - totalDebit : 0,
                },
                pagination = new
                {
                    filter.Page,
                    filter.PageSize,
                    TotalCount = totalCount,
                    TotalPages = (int)Math.Ceiling((double)totalCount / filter.PageSize)
                },
                data = linesWithBalance
            };
        }

        // Balance Générale
        public async Task<object> GetBalanceGeneraleAsync(BalanceGeneraleFilterDTO filter)
        {
            // Build accounts query
            var accountQuery = _db.Accounts
                .AsNoTracking()
                .AsQueryable();

            if (filter.AccountPlanId.HasValue)
                accountQuery = accountQuery.Where(a => a.AccountPlanId == filter.AccountPlanId.Value);

            if (filter.ActiveOnly)
                accountQuery = accountQuery.Where(a => a.IsActive);

            if (filter.Class.HasValue)
                accountQuery = accountQuery.Where(a => (int)a.Class == filter.Class.Value);

            // Only leaf accounts have movements — group accounts are summaries
            accountQuery = accountQuery.Where(a => a.IsLeaf);

            var dateFrom = filter.DateFrom.HasValue
                ? DateTime.SpecifyKind(filter.DateFrom.Value, DateTimeKind.Utc)
                : (DateTime?)null;

            var dateTo = filter.DateTo.HasValue
                ? DateTime.SpecifyKind(filter.DateTo.Value, DateTimeKind.Utc)
                : (DateTime?)null;

            // Fetch accounts with their aggregated movements
            var accounts = await accountQuery
                .OrderBy(a => a.Code)
                .Select(a => new
                {
                    a.Id,
                    a.Code,
                    a.Label,
                    Class = (int)a.Class,
                    Type = a.Type.ToString(),
                    Nature = a.Nature.ToString(),

                    // Sum only posted entries within date range
                    TotalDebit = a.JournalEntryLines
                        .Where(l =>
                            l.JournalEntry.Status == JournalEntryStatus.Posted &&
                            (filter.DateFrom == null || l.JournalEntry.EntryDate >= dateFrom.Value) &&
                            (filter.DateTo == null || l.JournalEntry.EntryDate <= dateTo.Value))
                        .Sum(l => l.Debit),

                    TotalCredit = a.JournalEntryLines
                        .Where(l =>
                            l.JournalEntry.Status == JournalEntryStatus.Posted &&
                            (filter.DateFrom == null || l.JournalEntry.EntryDate >= dateFrom.Value) &&
                            (filter.DateTo == null || l.JournalEntry.EntryDate <= dateTo.Value))
                        .Sum(l => l.Credit)
                })
                .ToListAsync();

            // Compute net balance and filter out zero-movement accounts
            var balanceRows = accounts
                .Select(a => new
                {
                    a.Id,
                    a.Code,
                    a.Label,
                    a.Class,
                    a.Type,
                    a.Nature,
                    a.TotalDebit,
                    a.TotalCredit,
                    NetBalance = a.TotalDebit - a.TotalCredit,
                    SoldeDebiteur = a.TotalDebit > a.TotalCredit
                        ? a.TotalDebit - a.TotalCredit : 0,
                    SoldeCrediteur = a.TotalCredit > a.TotalDebit
                        ? a.TotalCredit - a.TotalDebit : 0,
                })
                .Where(a => a.TotalDebit != 0 || a.TotalCredit != 0) // skip dormant accounts
                .ToList();

            // Grand totals — in a balanced set of books these must be equal
            var grandTotalDebit = balanceRows.Sum(a => a.TotalDebit);
            var grandTotalCredit = balanceRows.Sum(a => a.TotalCredit);

            // Group by class for the class-level summary
            var classSummary = balanceRows
                .GroupBy(a => a.Class)
                .OrderBy(g => g.Key)
                .Select(g => new
                {
                    Class = g.Key,
                    TotalDebit = g.Sum(a => a.TotalDebit),
                    TotalCredit = g.Sum(a => a.TotalCredit),
                    NetBalance = g.Sum(a => a.NetBalance),
                    AccountCount = g.Count()
                })
                .ToList();

            // success response
            return new
            {
                success = true,
                grandTotals = new
                {
                    TotalDebit = grandTotalDebit,
                    TotalCredit = grandTotalCredit,
                    // Should always be 0 in a correctly kept double-entry system
                    Difference = grandTotalDebit - grandTotalCredit,
                    IsBalanced = grandTotalDebit == grandTotalCredit
                },
                classSummary,
                data = balanceRows
            };
        }

        // Balance Âgée
        public async Task<object> GetBalanceAgeeAsync(BalanceAgeeFilterDTO filter)
        {
            var asOf = DateTime.SpecifyKind(
                filter.AsOfDate.Date,
                DateTimeKind.Utc
            );

            // Fetch all unmatched lines from posted entries up to asOfDate
            var linesQuery = _db.JournalEntryLines
                .AsNoTracking()
                .Where(l =>
                    l.MatchingId == null &&
                    l.JournalEntry.Status == JournalEntryStatus.Posted &&
                    l.JournalEntry.EntryDate <= asOf);

            if (filter.Class.HasValue)
                linesQuery = linesQuery
                    .Where(l => (int)l.Account.Class == filter.Class.Value);

            if (filter.AccountPlanId.HasValue)
                linesQuery = linesQuery
                    .Where(l => l.Account.AccountPlanId == filter.AccountPlanId.Value);

            var lines = await linesQuery
                .Select(l => new
                {
                    l.AccountId,
                    AccountCode = l.Account.Code,
                    AccountLabel = l.Account.Label,
                    EntryDate = l.JournalEntry.EntryDate,
                    l.Debit,
                    l.Credit,
                    // Age in days from entry date to asOfDate
                    AgeDays = (int)(asOf - l.JournalEntry.EntryDate.Date).TotalDays
                })
                .ToListAsync();

            // Group by account and bucket by age
            var ageeRows = lines
                .GroupBy(l => new { l.AccountId, l.AccountCode, l.AccountLabel })
                .OrderBy(g => g.Key.AccountCode)
                .Select(g =>
                {
                    var netBalance = g.Sum(l => l.Debit) - g.Sum(l => l.Credit);
                    return new
                    {
                        g.Key.AccountId,
                        g.Key.AccountCode,
                        g.Key.AccountLabel,
                        NetBalance = netBalance,

                        // Age buckets — standard aging buckets
                        Current = g.Where(l => l.AgeDays <= 30)
                                     .Sum(l => l.Debit - l.Credit),
                        Days31_60 = g.Where(l => l.AgeDays is > 30 and <= 60)
                                     .Sum(l => l.Debit - l.Credit),
                        Days61_90 = g.Where(l => l.AgeDays is > 60 and <= 90)
                                     .Sum(l => l.Debit - l.Credit),
                        Over90    = g.Where(l => l.AgeDays > 90)
                                     .Sum(l => l.Debit - l.Credit),
                    };
                })
                .Where(r => r.NetBalance != 0) // skip fully settled accounts
                .ToList();

            // Column totals
            return new
            {
                success = true,
                asOfDate = asOf,
                totals = new
                {
                    NetBalance = ageeRows.Sum(r => r.NetBalance),
                    Current = ageeRows.Sum(r => r.Current),
                    Days31_60 = ageeRows.Sum(r => r.Days31_60),
                    Days61_90 = ageeRows.Sum(r => r.Days61_90),
                    Over90 = ageeRows.Sum(r => r.Over90)
                },
                data = ageeRows
            };
        }
    }
}