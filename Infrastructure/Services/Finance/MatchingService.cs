using ERP_Platform_API.Application.DTOs.Finance;
using ERP_Platform_API.Application.Enums.Finance;
using ERP_Platform_API.Application.Interfaces.Finance;
using ERP_Platform_API.Domain.Entities.Finance;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.Finance
{
    public class AccountMatchingService(AppDbContext db) : IAccountMatchingService
    {
        private readonly AppDbContext _db = db;

        // GET UNMATCHED LINES
        public async Task<object> GetUnmatchedLinesAsync(int accountId)
        {
            // Verify account exists
            var account = await _db.Accounts
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == accountId)
                    ?? throw new KeyNotFoundException("Account not found.");

            var lines = await _db.JournalEntryLines
                .AsNoTracking()
                .Where(l =>
                    l.AccountId == accountId &&
                    l.MatchingId == null &&  // not yet matched
                    l.JournalEntry.Status == JournalEntryStatus.Posted) // posted entries only
                .OrderBy(l => l.JournalEntry.EntryDate)
                .Select(l => new
                {
                    l.Id,
                    l.JournalEntryId,
                    EntryReference = l.JournalEntry.Reference,
                    EntryDate = l.JournalEntry.EntryDate,
                    JournalType = l.JournalEntry.JournalType.ToString(),
                    l.Debit,
                    l.Credit,
                    l.Description
                })
                .ToListAsync();

            var totalUnmatchedDebit = lines.Sum(l => l.Debit);
            var totalUnmatchedCredit = lines.Sum(l => l.Credit);

            // success response
            return new
            {
                success = true,
                accountId,
                AccountCode = account.Code,
                AccountLabel = account.Label,
                TotalUnmatchedDebit = totalUnmatchedDebit,
                TotalUnmatchedCredit = totalUnmatchedCredit,
                // Net balance tells you how much is still open on this account
                NetBalance = totalUnmatchedDebit - totalUnmatchedCredit,
                Total = lines.Count,
                data = lines
            };
        }

        // MATCH
        public async Task<object> MatchAsync(CreateMatchingDTO dto, int UserId)
        {
            // Need at least 2 lines to form a matching
            if (dto.LineIds.Count < 2)
                throw new ArgumentException("At least 2 lines are required to create a matching.");

            // Fetch all selected lines with their entry status
            var lines = await _db.JournalEntryLines
                .Include(l => l.JournalEntry)
                .Where(l => dto.LineIds.Contains(l.Id))
                .ToListAsync();

            // Check all requested lines were found
            var missingIds = dto.LineIds.Except(lines.Select(l => l.Id)).ToList();
            if (missingIds.Count != 0)
                throw new KeyNotFoundException(
                    $"Line(s) not found: {string.Join(", ", missingIds)}.");

            // All lines must belong to the same account
            var accountIds = lines.Select(l => l.AccountId).Distinct().ToList();
            if (accountIds.Count > 1)
                throw new InvalidOperationException(
                    "All lines in a matching must belong to the same account.");

            // Confirm the account matches what was sent in the DTO
            if (accountIds.First() != dto.AccountId)
                throw new InvalidOperationException(
                    "The selected lines do not belong to the specified account.");

            // All lines must come from posted entries
            var nonPostedLines = lines
                .Where(l => l.JournalEntry.Status != JournalEntryStatus.Posted)
                .ToList();

            if (nonPostedLines.Count != 0)
                throw new InvalidOperationException(
                    "Only lines from posted journal entries can be matched.");

            // None of the lines can already be matched
            var alreadyMatched = lines.Where(l => l.MatchingId != null).ToList();
            if (alreadyMatched.Count != 0)
                throw new InvalidOperationException(
                    $"{alreadyMatched.Count} line(s) are already matched. Unmatch them first.");

            // Lines must balance — sum of debits must equal sum of credits
            var totalDebit = lines.Sum(l => l.Debit);
            var totalCredit = lines.Sum(l => l.Credit);

            if (totalDebit != totalCredit)
                throw new InvalidOperationException(
                    $"Selected lines are not balanced. " +
                    $"Total debit ({totalDebit:F3}) ≠ total credit ({totalCredit:F3}). " +
                    $"Difference: {Math.Abs(totalDebit - totalCredit):F3}.");

            // Generate sequential matching code for this account — e.g. A001, A002...
            var matchingCode = await GenerateMatchingCodeAsync(dto.AccountId);

            // Create the matching record
            var matching = new AccountMatching
            {
                AccountId = dto.AccountId,
                MatchingCode = matchingCode,
                MatchedAt = DateTime.UtcNow,
                MatchedByUserId = UserId,
                IsReversed = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

            _db.AccountMatchings.Add(matching);
            await _db.SaveChangesAsync(); // save first to get matching.Id

            // Link all selected lines to this matching
            foreach (var line in lines)
            {
                line.MatchingId = matching.Id;
                line.UpdatedAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = $"Lines matched successfully under code '{matchingCode}'.",
                data = new
                {
                    matching.Id,
                    matching.MatchingCode,
                    matching.AccountId,
                    matching.MatchedAt,
                    TotalDebit = totalDebit,
                    TotalCredit = totalCredit,
                    LinesMatched = lines.Count
                }
            };
        }

        // UNMATCH (Délettrage)
        public async Task<object> UnmatchAsync(int matchingId, int userId)
        {
            var matching = await _db.AccountMatchings
                .Include(m => m.Lines)
                .FirstOrDefaultAsync(m => m.Id == matchingId)
                    ?? throw new KeyNotFoundException("Matching not found.");

            if (matching.IsReversed)
                throw new InvalidOperationException(
                    "This matching has already been reversed.");

            // Detach all lines from this matching
            foreach (var line in matching.Lines)
            {
                line.MatchingId = null;
                line.UpdatedAt = DateTime.UtcNow;
            }

            // Mark as reversed — keep the record for audit trail, never hard delete
            matching.IsReversed = true;
            matching.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = $"Matching '{matching.MatchingCode}' reversed successfully. " +
                          $"{matching.Lines.Count} line(s) are now unmatched."
            };
        }

        // GET ALL
        public async Task<object> GetAllAsync(MatchingFilterDTO filter)
        {
            var query = _db.AccountMatchings
                .AsNoTracking()
                .AsQueryable();

            if (filter.AccountId.HasValue)
                query = query.Where(m => m.AccountId == filter.AccountId.Value);

            if (filter.IsReversed.HasValue)
                query = query.Where(m => m.IsReversed == filter.IsReversed.Value);

            if (filter.DateFrom.HasValue)
                query = query.Where(m => m.MatchedAt >= filter.DateFrom.Value);

            if (filter.DateTo.HasValue)
                query = query.Where(m => m.MatchedAt <= filter.DateTo.Value);

            var totalCount = await query.CountAsync();

            var matchings = await query
                .OrderByDescending(m => m.MatchedAt)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(m => new
                {
                    m.Id,
                    m.MatchingCode,
                    m.AccountId,
                    AccountCode = m.Account.Code,
                    AccountLabel = m.Account.Label,
                    m.MatchedAt,
                    MatchedBy = m.MatchedBy.FirstName + " " + m.MatchedBy.LastName,
                    m.IsReversed,
                    TotalDebit = m.Lines.Sum(l => l.Debit),
                    TotalCredit = m.Lines.Sum(l => l.Credit),
                    LinesCount = m.Lines.Count
                })
                .ToListAsync();

            // success response
            return new
            {
                success = true,
                pagination = new
                {
                    filter.Page,
                    filter.PageSize,
                    TotalCount = totalCount,
                    TotalPages = (int)Math.Ceiling((double)totalCount / filter.PageSize)
                },
                data = matchings
            };
        }

        // GET BY ID
        public async Task<object> GetByIdAsync(int matchingId)
        {
            var matching = await _db.AccountMatchings
                .AsNoTracking()
                .Where(m => m.Id == matchingId)
                .Select(m => new
                {
                    m.Id,
                    m.MatchingCode,
                    m.AccountId,
                    AccountCode = m.Account.Code,
                    AccountLabel = m.Account.Label,
                    m.MatchedAt,
                    MatchedBy = m.MatchedBy.FirstName + " " + m.MatchedBy.LastName,
                    m.IsReversed,
                    m.CreatedAt,
                    m.UpdatedAt,
                    TotalDebit = m.Lines.Sum(l => l.Debit),
                    TotalCredit = m.Lines.Sum(l => l.Credit),
                    Lines = m.Lines
                        .OrderBy(l => l.JournalEntry.EntryDate)
                        .Select(l => new
                        {
                            l.Id,
                            l.JournalEntryId,
                            EntryReference = l.JournalEntry.Reference,
                            EntryDate = l.JournalEntry.EntryDate,
                            l.Debit,
                            l.Credit,
                            l.Description
                        })
                })
                .FirstOrDefaultAsync()
                    ?? throw new KeyNotFoundException("Matching not found.");

            // success respone
            return new { 
                success = true, 
                data = matching 
            };
        }


        // PRIVATE HELPERS
        // Generates the next sequential code for an account: A001 → A002 → ... → A999 → B001
        private async Task<string> GenerateMatchingCodeAsync(int accountId)
        {
            var lastCode = await _db.AccountMatchings
                .Where(m => m.AccountId == accountId)
                .OrderByDescending(m => m.Id)
                .Select(m => m.MatchingCode)
                .FirstOrDefaultAsync();

            if (lastCode == null)
                return "A001";

            // Parse last code — letter prefix + numeric suffix e.g. "A001"
            var letter = lastCode[0];
            var number = int.Parse(lastCode[1..]);

            if (number < 999)
                return $"{letter}{(number + 1):D3}";

            // Roll over: Z999 → can't go further — shouldn't happen in practice
            if (letter == 'Z')
                throw new InvalidOperationException(
                    "Matching code limit reached for this account.");

            return $"{(char)(letter + 1)}001";
        }
    }
}