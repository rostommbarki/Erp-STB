using ERP_Platform_API.Application.DTOs.Finance;
using ERP_Platform_API.Application.Enums.Finance;
using ERP_Platform_API.Application.Interfaces.Finance;
using ERP_Platform_API.Domain.Entities.Finance;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.Finance
{
    /*
        Monthly:                            Annual (includes monthly + extra):
        1. Verify no draft entries          1. Verify no draft entries
        2. Verify GL is balanced            2. Verify GL is balanced
        3. Acknowledge budget alerts        3. Acknowledge budget alerts
        4. Review unmatched lines           4. Review unmatched lines
        5. Confirm bank reconciliation      5. Confirm bank reconciliation
        6. Approve by finance director      6. Generate adjustment entries
                                            7. Generate financial statements
                                            8. Approve by finance director
    */
    public class PeriodClosureService(AppDbContext db) : IPeriodClosureService
    {
        private readonly AppDbContext _db = db;

        // Initiate a Closure
        public async Task<object> InitiateAsync(InitiateClosureDTO dto, int initiatedByUserId)
        {
            // Validate month range for monthly closures
            if (dto.Type == ClosureType.Monthly && (dto.Month < 1 || dto.Month > 12))
                throw new ArgumentException("Month must be between 1 and 12.");

            // Validate year is reasonable
            var currentYear = DateTime.UtcNow.Year;
            if (dto.Year < currentYear - 2 || dto.Year > currentYear + 1)
                throw new ArgumentException(
                    $"Year must be between {currentYear - 2} and {currentYear + 1}.");

            // Check closure doesn't already exist for this period
            var exists = await _db.PeriodClosures.AnyAsync(p =>
                p.Year == dto.Year &&
                p.Type == dto.Type &&
                (dto.Type == ClosureType.Annual || p.Month == dto.Month) &&
                p.Status != ClosureStatus.Reopened);

            if (exists)
                throw new InvalidOperationException(
                    $"A closure already exists for " +
                    $"{(dto.Type == ClosureType.Monthly ? $"{dto.Month}/{dto.Year}" : dto.Year.ToString())}.");

            // For monthly closure: ensure previous month is closed
            if (dto.Type == ClosureType.Monthly)
            {
                var prevMonth = dto.Month == 1 ? 12 : dto.Month - 1;
                var prevYear = dto.Month == 1 ? dto.Year - 1 : dto.Year;

                // Only enforce if not the very first closure
                var anyClosureExists = await _db.PeriodClosures.AnyAsync();
                if (anyClosureExists)
                {
                    var prevClosed = await _db.PeriodClosures.AnyAsync(p =>
                        p.Year == prevYear &&
                        p.Month == prevMonth &&
                        p.Type == ClosureType.Monthly &&
                        p.Status == ClosureStatus.Completed);

                    if (!prevClosed)
                        throw new InvalidOperationException(
                            $"Cannot close {dto.Month}/{dto.Year} — " +
                            $"previous period {prevMonth}/{prevYear} is not yet closed.");
                }
            }

            // For annual closure: ensure all 12 monthly closures are done
            if (dto.Type == ClosureType.Annual)
            {
                var closedMonths = await _db.PeriodClosures
                    .CountAsync(p =>
                        p.Year == dto.Year &&
                        p.Type == ClosureType.Monthly &&
                        p.Status == ClosureStatus.Completed);

                if (closedMonths < 12)
                    throw new InvalidOperationException(
                        $"Cannot initiate annual closure for {dto.Year} — " +
                        $"only {closedMonths}/12 monthly closures are completed.");
            }

            // Seed checklist steps based on closure type
            var steps = BuildChecklistSteps(dto.Type);

            var closure = new PeriodClosure
            {
                Month = dto.Type == ClosureType.Annual ? 0 : dto.Month,
                Year = dto.Year,
                Type = dto.Type,
                Status = ClosureStatus.InProgress,
                ClosedByUserId = initiatedByUserId,
                ChecklistItems = steps,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

            _db.PeriodClosures.Add(closure);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = $"Closure initiated for " +
                          $"{(dto.Type == ClosureType.Monthly ? $"{dto.Month}/{dto.Year}" : dto.Year.ToString())}.",
                data = new
                {
                    closure.Id,
                    closure.Month,
                    closure.Year,
                    Type = closure.Type.ToString(),
                    Status = closure.Status.ToString(),
                    TotalSteps = steps.Count,
                    AutoSteps = steps.Count(s => s.IsAutoValidated),
                    ManualSteps = steps.Count(s => !s.IsAutoValidated)
                }
            };
        }

        // Run Auto Validations
        public async Task<object> RunAutoValidationsAsync(int closureId)
        {
            var closure = await _db.PeriodClosures
                .Include(c => c.ChecklistItems)
                .FirstOrDefaultAsync(c => c.Id == closureId)
                    ?? throw new KeyNotFoundException("Closure not found.");

            if (closure.Status == ClosureStatus.Completed)
                throw new InvalidOperationException("Period is already closed.");

            var autoSteps = closure.ChecklistItems
                .Where(s => s.IsAutoValidated && !s.IsCompleted)
                .OrderBy(s => s.Order)
                .ToList();

            var results = new List<object>();

            foreach (var step in autoSteps)
            {
                var (passed, detail) = await RunAutoValidationAsync(step.StepName, closure);

                step.AutoValidationPassed = passed;
                step.AutoValidationDetail = detail;
                step.IsCompleted = passed;
                step.CompletedAt = passed ? DateTime.UtcNow : null;
                step.UpdatedAt = DateTime.UtcNow;

                results.Add(new
                {
                    step.Id,
                    step.StepName,
                    Passed = passed,
                    Detail = detail
                });
            }

            closure.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            var allAutoPassed = autoSteps.All(s => s.AutoValidationPassed == true);

            // success response
            return new
            {
                success = true,
                AllAutoPassed = allAutoPassed,
                message = allAutoPassed
                    ? "All automatic validations passed. You can now complete the manual steps."
                    : "Some validations failed. Please resolve the issues and run again.",
                data = results
            };
        }

        // Complete a Step
        public async Task<object> CompleteStepAsync(
            int closureId,
            CompleteChecklistStepDTO dto,
            int userId)
        {
            var closure = await _db.PeriodClosures
                .Include(c => c.ChecklistItems)
                .FirstOrDefaultAsync(c => c.Id == closureId)
                    ?? throw new KeyNotFoundException("Closure not found.");

            if (closure.Status == ClosureStatus.Completed)
                throw new InvalidOperationException("Period is already closed.");

            var step = closure.ChecklistItems.FirstOrDefault(s => s.Id == dto.StepId)
                ?? throw new KeyNotFoundException("Checklist step not found.");

            if (step.IsAutoValidated)
                throw new InvalidOperationException(
                    "This step is auto-validated. Run auto validations instead.");

            if (step.IsCompleted)
                throw new InvalidOperationException("This step is already completed.");

            // Enforce step ordering — previous step must be done first
            var previousStep = closure.ChecklistItems
                .FirstOrDefault(s => s.Order == step.Order - 1);

            if (previousStep != null && !previousStep.IsCompleted)
                throw new InvalidOperationException(
                    $"Complete step '{previousStep.StepName}' first.");

            step.IsCompleted = true;
            step.Notes = dto.Notes?.Trim();
            step.CompletedAt = DateTime.UtcNow;
            step.CompletedByUserId = userId;
            step.UpdatedAt = DateTime.UtcNow;
            closure.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            var completedCount = closure.ChecklistItems.Count(s => s.IsCompleted);
            var totalCount = closure.ChecklistItems.Count;

            // success response
            return new
            {
                success = true,
                message = $"Step '{step.StepName}' completed.",
                progress = new
                {
                    Completed = completedCount,
                    Total = totalCount,
                    Percentage = Math.Round((double)completedCount / totalCount * 100, 1),
                    AllDone = completedCount == totalCount
                }
            };
        }

        // Finalize (lock the period)
        public async Task<object> FinalizeAsync(int closureId, int userId)
        {
            var closure = await _db.PeriodClosures
                .Include(c => c.ChecklistItems)
                .FirstOrDefaultAsync(c => c.Id == closureId)
                    ?? throw new KeyNotFoundException("Closure not found.");

            if (closure.Status == ClosureStatus.Completed)
                throw new InvalidOperationException("Period is already closed.");

            // All checklist steps must be completed before finalizing
            var incompleteSteps = closure.ChecklistItems
                .Where(s => !s.IsCompleted)
                .OrderBy(s => s.Order)
                .Select(s => s.StepName)
                .ToList();

            if (incompleteSteps.Count != 0)
                throw new InvalidOperationException(
                    $"Cannot finalize — the following steps are incomplete: " +
                    $"{string.Join(", ", incompleteSteps)}.");

            // Lock the period
            closure.Status = ClosureStatus.Completed;
            closure.ClosedAt = DateTime.UtcNow;
            closure.ClosedByUserId = userId;
            closure.UpdatedAt = DateTime.UtcNow;

            // Lock all journal entries in this period
            var periodStart = closure.Type == ClosureType.Annual
                ? new DateTime(closure.Year, 1, 1)
                : new DateTime(closure.Year, closure.Month, 1);

            var periodEnd = closure.Type == ClosureType.Annual
                ? new DateTime(closure.Year, 12, 31, 23, 59, 59)
                : new DateTime(closure.Year, closure.Month,
                    DateTime.DaysInMonth(closure.Year, closure.Month), 23, 59, 59);

            await _db.JournalEntries
                .Where(e =>
                    e.EntryDate >= periodStart &&
                    e.EntryDate <= periodEnd &&
                    e.Status == JournalEntryStatus.Posted)
                .ExecuteUpdateAsync(e => e
                    .SetProperty(x => x.IsLocked, true)
                    .SetProperty(x => x.UpdatedAt, DateTime.UtcNow));

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = $"Period " +
                          $"{(closure.Type == ClosureType.Monthly ? $"{closure.Month}/{closure.Year}" : closure.Year.ToString())} " +
                          $"has been closed and locked successfully.",
                data = new
                {
                    closure.Id,
                    closure.ClosedAt,
                    PeriodStart = periodStart,
                    PeriodEnd = periodEnd,
                }
            };
        }

        // Reopen a Closure
        public async Task<object> ReopenAsync(int closureId, ReopenClosureDTO dto, int userId)
        {
            var closure = await _db.PeriodClosures
                .FirstOrDefaultAsync(c => c.Id == closureId)
                    ?? throw new KeyNotFoundException("Closure not found.");

            if (closure.Status != ClosureStatus.Completed)
                throw new InvalidOperationException("Only completed closures can be reopened.");

            // If annual closure is being reopened, block if any subsequent year is closed
            if (closure.Type == ClosureType.Annual)
            {
                var subsequentClosed = await _db.PeriodClosures.AnyAsync(p =>
                    p.Year > closure.Year &&
                    p.Type == ClosureType.Annual &&
                    p.Status == ClosureStatus.Completed);

                if (subsequentClosed)
                    throw new InvalidOperationException(
                        $"Cannot reopen {closure.Year} — a subsequent annual closure exists. " +
                        "Reopen in reverse order.");
            }

            // Unlock all journal entries in this period
            var periodStart = closure.Type == ClosureType.Annual
                ? new DateTime(closure.Year, 1, 1)
                : new DateTime(closure.Year, closure.Month, 1);

            var periodEnd = closure.Type == ClosureType.Annual
                ? new DateTime(closure.Year, 12, 31, 23, 59, 59)
                : new DateTime(closure.Year, closure.Month,
                    DateTime.DaysInMonth(closure.Year, closure.Month), 23, 59, 59);

            await _db.JournalEntries
                .Where(e =>
                    e.EntryDate >= periodStart &&
                    e.EntryDate <= periodEnd)
                .ExecuteUpdateAsync(e => e
                    .SetProperty(x => x.IsLocked, false)
                    .SetProperty(x => x.UpdatedAt, DateTime.UtcNow));

            closure.Status = ClosureStatus.Reopened;
            closure.ReopenReason = dto.Reason.Trim();
            closure.ReopenedByUserId = userId;
            closure.ReopenedAt = DateTime.UtcNow;
            closure.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = $"Period reopened. All journal entries in this period are now editable.",
                data = new
                {
                    closure.Id,
                    closure.ReopenReason,
                    closure.ReopenedAt
                }
            };
        }

        // Get All
        public async Task<object> GetAllAsync(PeriodClosureFilterDTO filter)
        {
            var query = _db.PeriodClosures.AsNoTracking().AsQueryable();

            if (filter.Year.HasValue)
                query = query.Where(c => c.Year == filter.Year.Value);

            if (filter.Type.HasValue)
                query = query.Where(c => c.Type == filter.Type.Value);

            if (filter.Status.HasValue)
                query = query.Where(c => c.Status == filter.Status.Value);

            var closures = await query
                .OrderByDescending(c => c.Year)
                .ThenByDescending(c => c.Month)
                .Select(c => new
                {
                    c.Id,
                    c.Month,
                    c.Year,
                    Type = c.Type.ToString(),
                    Status = c.Status.ToString(),
                    c.ClosedAt,
                    ClosedBy = c.ClosedBy != null
                        ? c.ClosedBy.FirstName + " " + c.ClosedBy.LastName
                        : null,
                    TotalSteps = c.ChecklistItems.Count,
                    CompletedSteps = c.ChecklistItems.Count(s => s.IsCompleted),
                    c.CreatedAt
                })
                .ToListAsync();

            // success response
            return new { 
                success = true, 
                total = closures.Count, 
                data = closures 
            };
        }

        // Get By ID
        public async Task<object> GetByIdAsync(int closureId)
        {
            var closure = await _db.PeriodClosures
                .AsNoTracking()
                .Where(c => c.Id == closureId)
                .Select(c => new
                {
                    c.Id,
                    c.Month,
                    c.Year,
                    Type = c.Type.ToString(),
                    Status = c.Status.ToString(),
                    c.ClosedAt,
                    ClosedBy = c.ClosedBy != null
                        ? c.ClosedBy.FirstName + " " + c.ClosedBy.LastName
                        : null,
                    c.ReopenReason,
                    c.ReopenedAt,
                    ReopenedBy = c.ReopenedBy != null
                        ? c.ReopenedBy.FirstName + " " + c.ReopenedBy.LastName
                        : null,
                    c.CreatedAt,
                    c.UpdatedAt,
                    Progress = new
                    {
                        Total = c.ChecklistItems.Count,
                        Completed = c.ChecklistItems.Count(s => s.IsCompleted),
                        Percentage = c.ChecklistItems.Count == 0 ? 0 :
                            Math.Round(
                                (double)c.ChecklistItems.Count(s => s.IsCompleted) /
                                c.ChecklistItems.Count * 100, 1)
                    },
                    ChecklistItems = c.ChecklistItems
                        .OrderBy(s => s.Order)
                        .Select(s => new
                        {
                            s.Id,
                            s.StepName,
                            s.Description,
                            s.Order,
                            s.IsAutoValidated,
                            s.IsCompleted,
                            s.AutoValidationPassed,
                            s.AutoValidationDetail,
                            s.Notes,
                            s.CompletedAt,
                            CompletedBy = s.CompletedBy != null
                                ? s.CompletedBy.FirstName + " " + s.CompletedBy.LastName
                                : null
                        })
                })
                .FirstOrDefaultAsync()
                    ?? throw new KeyNotFoundException("Closure not found.");

            // success response
            return new { 
                success = true, 
                data = closure 
            };
        }

        // PRIVATE: BUILD CHECKLIST STEPS
        private static List<ClosureChecklistItem> BuildChecklistSteps(ClosureType type)
        {
            var steps = new List<ClosureChecklistItem>
            {
                new() {
                    StepName = "NoDraftEntries",
                    Description = "Verify there are no draft journal entries in this period.",
                    Order = 1,
                    IsAutoValidated = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new() {
                    StepName = "GLBalanced",
                    Description = "Verify the general ledger is balanced (total debit = total credit).",
                    Order = 2,
                    IsAutoValidated = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new() {
                    StepName = "BudgetAlertsAcknowledged",
                    Description = "Verify all budget alerts for this period are acknowledged.",
                    Order = 3,
                    IsAutoValidated = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new() {
                    StepName = "ReviewUnmatchedLines",
                    Description = "Review and lettrer any remaining unmatched lines.",
                    Order = 4,
                    IsAutoValidated = false,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new() {
                    StepName = "BankReconciliation",
                    Description = "Confirm bank reconciliation is complete for this period.",
                    Order = 5,
                    IsAutoValidated = false,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
            };

            // Annual closure gets additional steps
            if (type == ClosureType.Annual)
            {
                steps.Add(new()
                {
                    StepName = "GenerateAdjustmentEntries",
                    Description = "Generate end-of-year adjustment and accrual entries.",
                    Order = 6,
                    IsAutoValidated = false,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
                steps.Add(new()
                {
                    StepName = "GenerateFinancialStatements",
                    Description = "Generate bilan, compte de résultat, and cash flow statement.",
                    Order = 7,
                    IsAutoValidated = false,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
            }

            // Approval is always the last step
            steps.Add(new()
            {
                StepName = "FinanceDirectorApproval",
                Description = "Final approval by the Finance Director.",
                Order = steps.Count + 1,
                IsAutoValidated = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });

            return steps;
        }

        // PRIVATE: RUN A SINGLE AUTO VALIDATION
        private async Task<(bool passed, string detail)> RunAutoValidationAsync(
            string stepName,
            PeriodClosure closure)
        {
            var periodStart = closure.Type == ClosureType.Annual
                ? new DateTime(closure.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                : new DateTime(closure.Year, closure.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            var periodEnd = closure.Type == ClosureType.Annual
                ? new DateTime(closure.Year, 12, 31, 23, 59, 59, DateTimeKind.Utc)
                : new DateTime(
                    closure.Year,
                    closure.Month,
                    DateTime.DaysInMonth(closure.Year, closure.Month),
                    23,
                    59,
                    59,
                    DateTimeKind.Utc
                );

            return stepName switch
            {
                "NoDraftEntries" => await CheckNoDraftEntriesAsync(periodStart, periodEnd),
                "GLBalanced" => await CheckGLBalancedAsync(periodStart, periodEnd),
                "BudgetAlertsAcknowledged" => await CheckBudgetAlertsAsync(closure.Year),
                _ => (false, $"Unknown auto-validation step: {stepName}.")
            };
        }

        // PRIVATE: CHECK FOR NON-DRAFT ENTRIES IN A JOURNAL
        private async Task<(bool, string)> CheckNoDraftEntriesAsync(
            DateTime periodStart,
            DateTime periodEnd)
        {
            var draftCount = await _db.JournalEntries.CountAsync(e =>
                e.EntryDate >= periodStart &&
                e.EntryDate <= periodEnd &&
                e.Status == JournalEntryStatus.Draft);

            return draftCount == 0
                ? (true, "No draft entries found in this period.")
                : (false, $"{draftCount} draft entry/entries found. Post or cancel them before closing.");
        }

        // PRIVATE: CHECK IF GRAND LIVRE IS BALANCED
        private async Task<(bool, string)> CheckGLBalancedAsync(
            DateTime periodStart,
            DateTime periodEnd)
        {
            var totals = await _db.JournalEntryLines
                .Where(l =>
                    l.JournalEntry.Status == JournalEntryStatus.Posted &&
                    l.JournalEntry.EntryDate >= periodStart &&
                    l.JournalEntry.EntryDate <= periodEnd)
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    TotalDebit = g.Sum(l => l.Debit),
                    TotalCredit = g.Sum(l => l.Credit)
                })
                .FirstOrDefaultAsync();

            if (totals == null)
                return (true, "No entries found in this period — GL is balanced by default.");

            var diff = Math.Abs(totals.TotalDebit - totals.TotalCredit);

            return diff == 0
                ? (true, $"GL is balanced. Total: {totals.TotalDebit:F3} TND.")
                : (false, $"GL is not balanced. " +
                          $"Debit: {totals.TotalDebit:F3} | " +
                          $"Credit: {totals.TotalCredit:F3} | " +
                          $"Difference: {diff:F3} TND.");
        }

        // PRIVATE: CHECK NON-ACKNOWLEDGED ALERTS
        private async Task<(bool, string)> CheckBudgetAlertsAsync(int year)
        {
            var unacknowledgedCount = await _db.BudgetAlerts.CountAsync(a =>
                !a.IsAcknowledged &&
                a.Budget.FiscalYear == year);

            return unacknowledgedCount == 0
                ? (true, "All budget alerts are acknowledged.")
                : (false, $"{unacknowledgedCount} unacknowledged budget alert(s) found.");
        }
    }
}