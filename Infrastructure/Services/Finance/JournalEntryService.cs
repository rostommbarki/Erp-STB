using ERP_Platform_API.Application.DTOs.Finance;
using ERP_Platform_API.Application.Enums.Finance;
using ERP_Platform_API.Application.Interfaces.Finance;
using ERP_Platform_API.Domain.Entities.Finance;
using ERP_Platform_API.Infrastructure.Data;
using ERP_Platform_API.Infrastructure.Migrations;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.Finance
{
    public class JournalEntryService(AppDbContext db, IBudgetService budgetService): IJournalEntryService
    {
        private readonly AppDbContext _db = db;
        private readonly IBudgetService _budgetService = budgetService;

        // Create a new Journal Entry
        public async Task<object> CreateAsync(CreateJournalEntryDTO dto, int userId)
        {
            // Double-entry requires at least 2 lines
            if (dto.Lines.Count < 2)
                throw new ArgumentException("A journal entry must have at least 2 lines.");

            // Validate each line — no line can have both debit and credit, or both zero
            foreach (var line in dto.Lines)
            {
                if (line.Debit < 0 || line.Credit < 0)
                    throw new ArgumentException("Debit and credit amounts cannot be negative.");

                if (line.Debit == 0 && line.Credit == 0)
                    throw new ArgumentException("Each line must have either a debit or a credit amount.");

                if (line.Debit > 0 && line.Credit > 0)
                    throw new ArgumentException("A line cannot have both a debit and a credit amount.");
            }

            // Balanced entry — total debits must equal total credits
            var totalDebit = dto.Lines.Sum(l => l.Debit);
            var totalCredit = dto.Lines.Sum(l => l.Credit);

            if (totalDebit != totalCredit)
                throw new ArgumentException(
                    $"Entry is not balanced. Total debit ({totalDebit:F3}) ≠ total credit ({totalCredit:F3}).");

            // Validate all accounts exist, are active, and are leaf accounts
            var accountIds = dto.Lines.Select(l => l.AccountId).Distinct().ToList();

            var accounts = await _db.Accounts
                .Where(a => accountIds.Contains(a.Id))
                .Select(a => new { a.Id, a.Code, a.Label, a.IsLeaf, a.IsActive })
                .ToListAsync();

            // Check all referenced accounts were found
            var missingIds = accountIds.Except(accounts.Select(a => a.Id)).ToList();
            if (missingIds.Count != 0)
                throw new KeyNotFoundException(
                    $"Account(s) not found: {string.Join(", ", missingIds)}.");

            // Check no inactive accounts
            var inactiveAccounts = accounts.Where(a => !a.IsActive).ToList();
            if (inactiveAccounts.Count != 0)
                throw new InvalidOperationException(
                    $"Cannot post to inactive account(s): {string.Join(", ", inactiveAccounts.Select(a => a.Code))}.");

            // Check no group (non-leaf) accounts
            var groupAccounts = accounts.Where(a => !a.IsLeaf).ToList();
            if (groupAccounts.Count != 0)
                throw new InvalidOperationException(
                    $"Cannot post to group account(s): {string.Join(", ", groupAccounts.Select(a => a.Code))}. Use leaf accounts only.");

            // generate reference automatically
            var year = dto.EntryDate.Year;
            var count = await _db.JournalEntries.CountAsync(e => e.EntryDate.Year == year) + 1;
            var reference = $"JNL-{year}-{count:D5}";

            // Check entry date is not in a closed period
            await EnsurePeriodIsOpenAsync(dto.EntryDate);

            // Build entry and lines
            var entry = new JournalEntry
            {
                Reference = reference,
                Description = dto.Description.Trim(),
                EntryDate = dto.EntryDate,
                JournalType = dto.JournalType,
                Status = JournalEntryStatus.Draft,
                CreatedByUserId = userId,
                IsLocked = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                Lines = dto.Lines.Select(l => new JournalEntryLine
                {
                    AccountId = l.AccountId,
                    Debit = l.Debit,
                    Credit = l.Credit,
                    Description = l.Description?.Trim(),
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                }).ToList()
            };

            _db.JournalEntries.Add(entry);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Journal entry created as draft.",
                data = new
                {
                    entry.Id,
                    entry.Reference,
                    entry.Description,
                    entry.EntryDate,
                    JournalType = entry.JournalType.ToString(),
                    Status = entry.Status.ToString(),
                    TotalDebit = totalDebit,
                    TotalCredit = totalCredit,
                    LinesCount = entry.Lines.Count
                }
            };
        }


        // Get all Journal Entries
        public async Task<object> GetAllAsync(JournalEntryFilterDTO filter)
        {
            var query = _db.JournalEntries
                .AsNoTracking()
                .AsQueryable();

            // Apply filters
            if (filter.JournalType.HasValue)
                query = query.Where(e => e.JournalType == filter.JournalType.Value);

            if (filter.Status.HasValue)
                query = query.Where(e => e.Status == filter.Status.Value);

            if (filter.DateFrom.HasValue)
                query = query.Where(e => e.EntryDate >= filter.DateFrom.Value);

            if (filter.DateTo.HasValue)
                query = query.Where(e => e.EntryDate <= filter.DateTo.Value);

            // Filter by account involved — checks if any line uses this account
            if (filter.AccountId.HasValue)
                query = query.Where(e => e.Lines.Any(l => l.AccountId == filter.AccountId.Value));

            var totalCount = await query.CountAsync();

            var entries = await query
                .OrderByDescending(e => e.EntryDate)
                .ThenByDescending(e => e.CreatedAt)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(e => new
                {
                    e.Id,
                    e.Reference,
                    e.Description,
                    e.EntryDate,
                    JournalType = e.JournalType.ToString(),
                    Status = e.Status.ToString(),
                    e.IsLocked,
                    PostedBy = e.PostedBy.FirstName + " " + e.PostedBy.LastName,
                    e.PostedAt,
                    TotalDebit = e.Lines.Sum(l => l.Debit),
                    TotalCredit = e.Lines.Sum(l => l.Credit),
                    LinesCount = e.Lines.Count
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
                data = entries
            };
        }

        // Get Journal Entry by ID
        public async Task<object> GetByIdAsync(int id)
        {
            var entry = await _db.JournalEntries
                .AsNoTracking()
                .Where(e => e.Id == id)
                .Select(e => new
                {
                    e.Id,
                    e.Reference,
                    e.Description,
                    e.EntryDate,
                    JournalType = e.JournalType.ToString(),
                    Status = e.Status.ToString(),
                    e.IsLocked,
                    e.PostedAt,
                    PostedBy = e.PostedBy.FirstName + " " + e.PostedBy.LastName,
                    e.CreatedAt,
                    e.UpdatedAt,
                    TotalDebit = e.Lines.Sum(l => l.Debit),
                    TotalCredit = e.Lines.Sum(l => l.Credit),
                    Lines = e.Lines
                        .OrderBy(l => l.AccountId)
                        .Select(l => new
                        {
                            l.Id,
                            l.AccountId,
                            AccountCode = l.Account.Code,
                            AccountLabel = l.Account.Label,
                            l.Debit,
                            l.Credit,
                            l.Description,
                            l.MatchingId
                        })
                })
                .FirstOrDefaultAsync()
                    ?? throw new KeyNotFoundException("Journal entry not found.");

            // success response
            return new { 
                success = true, 
                data = entry 
            };
        }


        // Update Journal Entry
        public async Task<object> UpdateAsync(int id, UpdateJournalEntryDTO dto)
        {
            var entry = await _db.JournalEntries
                .Include(e => e.Lines)
                .FirstOrDefaultAsync(e => e.Id == id)
                    ?? throw new KeyNotFoundException("Journal entry not found.");

            // Only drafts can be modified
            if (entry.Status != JournalEntryStatus.Draft)
                throw new InvalidOperationException(
                    $"Only draft entries can be modified. This entry is '{entry.Status}'.");

            // Update header fields
            // if (dto.Reference != null)
            // {
            //     var referenceExists = await _db.JournalEntries
            //         .AnyAsync(e => e.Reference == dto.Reference.Trim() && e.Id != id);

            //     if (referenceExists)
            //         throw new InvalidOperationException(
            //             $"Reference '{dto.Reference}' is already used by another entry.");

            //     entry.Reference = dto.Reference.Trim();
            // }

            if (dto.Description != null) entry.Description = dto.Description.Trim();
            if (dto.EntryDate.HasValue)
            {
                await EnsurePeriodIsOpenAsync(dto.EntryDate.Value);
                entry.EntryDate = dto.EntryDate.Value;
            }
            if (dto.JournalType.HasValue) entry.JournalType = dto.JournalType.Value;

            // Replace lines if provided — validate same rules as create
            if (dto.Lines != null && dto.Lines.Count > 0)
            {
                if (dto.Lines.Count < 2)
                    throw new ArgumentException("A journal entry must have at least 2 lines.");

                foreach (var line in dto.Lines)
                {
                    if (line.Debit < 0 || line.Credit < 0)
                        throw new ArgumentException("Debit and credit amounts cannot be negative.");

                    if (line.Debit == 0 && line.Credit == 0)
                        throw new ArgumentException("Each line must have either a debit or a credit amount.");

                    if (line.Debit > 0 && line.Credit > 0)
                        throw new ArgumentException("A line cannot have both a debit and a credit amount.");
                }

                var totalDebit = dto.Lines.Sum(l => l.Debit);
                var totalCredit = dto.Lines.Sum(l => l.Credit);

                if (totalDebit != totalCredit)
                    throw new ArgumentException(
                        $"Entry is not balanced. Total debit ({totalDebit:F3}) ≠ total credit ({totalCredit:F3}).");

                // Validate accounts
                var accountIds = dto.Lines.Select(l => l.AccountId).Distinct().ToList();
                var accounts = await _db.Accounts
                    .Where(a => accountIds.Contains(a.Id))
                    .Select(a => new { a.Id, a.Code, a.IsLeaf, a.IsActive })
                    .ToListAsync();

                var inactiveAccounts = accounts.Where(a => !a.IsActive).ToList();
                if (inactiveAccounts.Count != 0)
                    throw new InvalidOperationException(
                        $"Cannot post to inactive account(s): {string.Join(", ", inactiveAccounts.Select(a => a.Code))}.");

                var groupAccounts = accounts.Where(a => !a.IsLeaf).ToList();
                if (groupAccounts.Count != 0)
                    throw new InvalidOperationException(
                        $"Cannot post to group account(s): {string.Join(", ", groupAccounts.Select(a => a.Code))}.");

                // Remove old lines and replace with new ones
                _db.JournalEntryLines.RemoveRange(entry.Lines);

                entry.Lines = dto.Lines.Select(l => new JournalEntryLine
                {
                    AccountId = l.AccountId,
                    Debit = l.Debit,
                    Credit = l.Credit,
                    Description = l.Description?.Trim(),
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                }).ToList();
            }

            entry.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Journal entry updated successfully.",
                data = new { entry.Id, entry.Reference, Status = entry.Status.ToString() }
            };
        }


        // Post a Journal Entry (Draft -> Posted)
        public async Task<object> PostAsync(int id, int postedByUserId)
        {
            var entry = await _db.JournalEntries
                .Include(e => e.Lines)
                .FirstOrDefaultAsync(e => e.Id == id)
                    ?? throw new KeyNotFoundException("Journal entry not found.");

            if (entry.Status == JournalEntryStatus.Posted)
                throw new InvalidOperationException("Journal Entries already posted");

            if (entry.Status != JournalEntryStatus.Draft)
                throw new InvalidOperationException(
                    $"Only draft entries can be posted. This entry is '{entry.Status}'.");

            // Final balance check before posting
            var totalDebit = entry.Lines.Sum(l => l.Debit);
            var totalCredit = entry.Lines.Sum(l => l.Credit);

            if (totalDebit != totalCredit)
                throw new InvalidOperationException(
                    $"Cannot post unbalanced entry. Total debit ({totalDebit:F3}) ≠ total credit ({totalCredit:F3}).");

            await EnsurePeriodIsOpenAsync(entry.EntryDate);

            entry.Status = JournalEntryStatus.Posted;
            entry.PostedByUserId = postedByUserId;
            entry.PostedAt = DateTime.UtcNow;
            entry.IsLocked = true;
            entry.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // Update budget consumption for each line in this entry
            foreach (var line in entry.Lines)
                await _budgetService.UpdateConsumptionAsync(line.AccountId, line.Debit, line.Credit);

            // success response
            return new
            {
                success = true,
                message = $"Journal entry '{entry.Reference}' posted successfully.",
                data = new
                {
                    entry.Id,
                    entry.Reference,
                    Status = entry.Status.ToString(),
                    entry.PostedAt
                }
            };
        }

        // Cancel a Journal Entry (Draft → Cancelled)
        public async Task<object> CancelAsync(int id, int postedByUserId)
        {
            var entry = await _db.JournalEntries
                .FirstOrDefaultAsync(e => e.Id == id)
                    ?? throw new KeyNotFoundException("Journal entry not found.");

            if (entry.Status != JournalEntryStatus.Draft)
                throw new InvalidOperationException(
                    $"Only draft entries can be cancelled. This entry is '{entry.Status}'.");

            entry.Status = JournalEntryStatus.Cancelled;
            entry.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = $"Journal entry '{entry.Reference}' cancelled."
            };
        }

        // DELETE (Draft only)
        public async Task<object> DeleteAsync(int id)
        {
            var entry = await _db.JournalEntries
                .Include(e => e.Lines)
                .FirstOrDefaultAsync(e => e.Id == id)
                    ?? throw new KeyNotFoundException("Journal entry not found.");

            if (entry.Status != JournalEntryStatus.Draft)
                throw new InvalidOperationException(
                    $"Only draft entries can be deleted. This entry is '{entry.Status}'.");

            // Journal entry lines will also be deleted due to Cascade DB relationship
            _db.JournalEntries.Remove(entry);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = $"Journal entry '{entry.Reference}' deleted."
            };
        }


        private async Task EnsurePeriodIsOpenAsync(DateTime entryDate)
        {
            var isClosed = await _db.PeriodClosures.AnyAsync(p =>
                p.Status == ClosureStatus.Completed &&
                p.Year == entryDate.Year &&
                (p.Type == ClosureType.Annual ||
                (p.Type == ClosureType.Monthly && p.Month == entryDate.Month)));

            if (isClosed)
                throw new InvalidOperationException(
                    $"The period {entryDate:MMMM yyyy} is closed. No entries can be posted.");
        }
    }
}