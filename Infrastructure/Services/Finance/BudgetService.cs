using ERP_Platform_API.Application.DTOs.Finance;
using ERP_Platform_API.Application.Enums.Finance;
using ERP_Platform_API.Application.Interfaces;
using ERP_Platform_API.Application.Interfaces.Finance;
using ERP_Platform_API.Domain.Entities.Finance;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.Finance
{
    public class BudgetService(AppDbContext db, IEmailService emailService) : IBudgetService
    {
        private readonly AppDbContext _db = db;
        private readonly IEmailService _emailService = emailService;

        // Create a Budget
        public async Task<object> CreateAsync(CreateBudgetDTO dto)
        {
            // Only one budget per department/agency/cost center per fiscal year
            var duplicate = await _db.Budgets.AnyAsync(b =>
                b.FiscalYear == dto.FiscalYear &&
                b.DepartmentId == dto.DepartmentId &&
                b.AgencyId == dto.AgencyId &&
                b.CostCenter == dto.CostCenter);

            if (duplicate)
                throw new InvalidOperationException(
                    "A budget already exists for this department, agency or cost center and fiscal year.");

            // Validate fiscal year is reasonable
            var currentYear = DateTime.UtcNow.Year;
            if (dto.FiscalYear < currentYear - 1 || dto.FiscalYear > currentYear + 2)
                throw new ArgumentException(
                    $"Fiscal year must be between {currentYear - 1} and {currentYear + 2}.");

            // Validate lines if provided
            if (dto.Lines.Count > 0)
            {
                var accountIds = dto.Lines.Select(l => l.AccountId).Distinct().ToList();

                // Check for duplicate accounts in lines
                if (accountIds.Count != dto.Lines.Count)
                    throw new ArgumentException(
                        "Budget lines cannot have duplicate accounts.");

                // Validate all accounts exist and are leaf accounts
                var accounts = await _db.Accounts
                    .Where(a => accountIds.Contains(a.Id))
                    .Select(a => new { a.Id, a.Code, a.IsLeaf, a.IsActive })
                    .ToListAsync();

                var missingIds = accountIds.Except(accounts.Select(a => a.Id)).ToList();
                if (missingIds.Count != 0)
                    throw new KeyNotFoundException(
                        $"Account(s) not found: {string.Join(", ", missingIds)}.");

                var invalidAccounts = accounts.Where(a => !a.IsLeaf || !a.IsActive).ToList();
                if (invalidAccounts.Count != 0)
                    throw new InvalidOperationException(
                        $"Account(s) must be active leaf accounts: " +
                        $"{string.Join(", ", invalidAccounts.Select(a => a.Code))}.");

                // Lines total must not exceed budget total amount
                var linesTotal = dto.Lines.Sum(l => l.AllocatedAmount);
                if (linesTotal > dto.TotalAmount)
                    throw new ArgumentException(
                        $"Sum of budget lines ({linesTotal:F3}) exceeds total budget amount ({dto.TotalAmount:F3}).");
            }

            // Build budget with lines
            var budget = new Budget
            {
                Name = dto.Name.Trim(),
                FiscalYear = dto.FiscalYear,
                DepartmentId = dto.DepartmentId,
                AgencyId = dto.AgencyId,
                CostCenter = dto.CostCenter?.Trim(),
                TotalAmount = dto.TotalAmount,
                IsApproved = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                Lines = dto.Lines.Select(l => new BudgetLine
                {
                    AccountId = l.AccountId,
                    AllocatedAmount = l.AllocatedAmount,
                    ConsumedAmount = 0,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                }).ToList()
            };

            _db.Budgets.Add(budget);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Budget created successfully.",
                data = new
                {
                    budget.Id,
                    budget.Name,
                    budget.FiscalYear,
                    budget.TotalAmount,
                    budget.IsApproved,
                    LinesCount = budget.Lines.Count
                }
            };
        }

        // Get All Budgets
        public async Task<object> GetAllAsync(BudgetFilterDTO filter)
        {
            var query = _db.Budgets.AsNoTracking().AsQueryable();

            if (filter.FiscalYear.HasValue)
                query = query.Where(b => b.FiscalYear == filter.FiscalYear.Value);

            if (filter.DepartmentId.HasValue)
                query = query.Where(b => b.DepartmentId == filter.DepartmentId.Value);

            if (filter.AgencyId.HasValue)
                query = query.Where(b => b.DepartmentId == filter.AgencyId.Value);

            if (filter.IsApproved.HasValue)
                query = query.Where(b => b.IsApproved == filter.IsApproved.Value);

            var totalCount = await query.CountAsync();

            var budgets = await query
                .OrderByDescending(b => b.FiscalYear)
                .ThenBy(b => b.Name)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(b => new
                {
                    b.Id,
                    b.Name,
                    b.FiscalYear,
                    b.CostCenter,
                    DepartmentName = b.Department != null ? b.Department.Name : null,
                    AgencyName = b.Agency != null ? b.Agency.Name : null,
                    b.TotalAmount,
                    TotalConsumed = b.Lines.Sum(l => l.ConsumedAmount),
                    ConsumptionRate = b.TotalAmount == 0 ? 0 :
                        Math.Round(b.Lines.Sum(l => l.ConsumedAmount) / b.TotalAmount * 100, 2),
                    b.IsApproved,
                    UnacknowledgedAlerts = b.Alerts.Count(a => !a.IsAcknowledged),
                    b.CreatedAt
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
                data = budgets
            };
        }

        // Get Budget by ID
        public async Task<object> GetByIdAsync(int id)
        {
            var budget = await _db.Budgets
                .AsNoTracking()
                .Where(b => b.Id == id)
                .Select(b => new
                {
                    b.Id,
                    b.Name,
                    b.FiscalYear,
                    b.CostCenter,
                    DepartmentName = b.Department != null ? b.Department.Name : null,
                    AgencyName = b.Agency != null ? b.Agency.Name : null,
                    b.TotalAmount,
                    TotalConsumed = b.Lines.Sum(l => l.ConsumedAmount),
                    TotalRemaining = b.TotalAmount - b.Lines.Sum(l => l.ConsumedAmount),
                    ConsumptionRate = b.TotalAmount == 0 ? 0 :
                        Math.Round(b.Lines.Sum(l => l.ConsumedAmount) / b.TotalAmount * 100, 2),
                    b.IsApproved,
                    b.CreatedAt,
                    b.UpdatedAt,
                    Lines = b.Lines
                        .OrderBy(l => l.Account.Code)
                        .Select(l => new
                        {
                            l.Id,
                            l.AccountId,
                            AccountCode = l.Account.Code,
                            AccountLabel = l.Account.Label,
                            l.AllocatedAmount,
                            l.ConsumedAmount,
                            l.RemainingAmount,
                            l.ConsumptionRate
                        }),
                    Alerts = b.Alerts
                        .OrderByDescending(a => a.TriggeredAt)
                        .Select(a => new
                        {
                            a.Id,
                            Threshold = a.Percentage.ToString(),
                            a.TriggeredAt,
                            a.IsAcknowledged
                        })
                })
                .FirstOrDefaultAsync()
                    ?? throw new KeyNotFoundException("Budget not found.");

            // success response
            return new { 
                success = true, 
                data = budget 
            };
        }

        // Update a Budget
        public async Task<object> UpdateAsync(int id, UpdateBudgetDTO dto)
        {
            var budget = await _db.Budgets.FindAsync(id)
                ?? throw new KeyNotFoundException("Budget not found.");

            // Approved budgets cannot be modified
            if (budget.IsApproved)
                throw new InvalidOperationException(
                    "Approved budgets cannot be modified. Revoke approval first.");

            if (dto.Name != null) budget.Name = dto.Name.Trim();
            if (dto.DepartmentId.HasValue) budget.DepartmentId = dto.DepartmentId.Value;
            if (dto.AgencyId.HasValue) budget.AgencyId = dto.AgencyId.Value;
            if (dto.CostCenter != null) budget.CostCenter = dto.CostCenter.Trim();
            if (dto.TotalAmount.HasValue) budget.TotalAmount = dto.TotalAmount.Value;
            budget.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Budget updated successfully.",
                data = new { budget.Id, budget.Name, budget.TotalAmount }
            };
        }

        // Approve a Budget
        public async Task<object> ApproveAsync(int id, int approvedByUserId)
        {
            var budget = await _db.Budgets
                .Include(b => b.Lines)
                .FirstOrDefaultAsync(b => b.Id == id)
                    ?? throw new KeyNotFoundException("Budget not found.");

            if (budget.IsApproved)
                throw new InvalidOperationException("Budget is already approved.");

            if (budget.Lines.Count == 0)
                throw new InvalidOperationException(
                    "Cannot approve a budget with no lines.");

            budget.IsApproved = true;
            budget.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = $"Budget '{budget.Name}' approved successfully."
            };
        }

        // Delete a Budget
        public async Task<object> DeleteAsync(int id)
        {
            var budget = await _db.Budgets.FindAsync(id)
                ?? throw new KeyNotFoundException("Budget not found.");

            if (budget.IsApproved)
                throw new InvalidOperationException(
                    "Approved budgets cannot be deleted.");

            _db.Budgets.Remove(budget);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = $"Budget '{budget.Name}' deleted successfully."
            };
        }

        // Add a Line for a Budget
        public async Task<object> AddLineAsync(int budgetId, CreateBudgetLineDTO dto)
        {
            var budget = await _db.Budgets
                .Include(b => b.Lines)
                .FirstOrDefaultAsync(b => b.Id == budgetId)
                    ?? throw new KeyNotFoundException("Budget not found.");

            if (budget.IsApproved)
                throw new InvalidOperationException(
                    "Cannot add lines to an approved budget.");

            // Check account not already in this budget
            var lineExists = budget.Lines.Any(l => l.AccountId == dto.AccountId);
            if (lineExists)
                throw new InvalidOperationException(
                    "This account already has a budget line in this budget.");

            // Validate account
            var account = await _db.Accounts
                .FirstOrDefaultAsync(a => a.Id == dto.AccountId)
                    ?? throw new KeyNotFoundException("Account not found.");

            if (!account.IsLeaf || !account.IsActive)
                throw new InvalidOperationException(
                    "Account must be an active leaf account.");

            // Check new line doesn't push lines total over budget total
            var currentLinesTotal = budget.Lines.Sum(l => l.AllocatedAmount);
            if (currentLinesTotal + dto.AllocatedAmount > budget.TotalAmount)
                throw new ArgumentException(
                    $"Adding this line would exceed the total budget amount of {budget.TotalAmount:F3}.");

            var line = new BudgetLine
            {
                BudgetId = budgetId,
                AccountId = dto.AccountId,
                AllocatedAmount = dto.AllocatedAmount,
                ConsumedAmount = 0,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

            _db.BudgetLines.Add(line);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Budget line added.",
                data = new
                {
                    line.Id,
                    line.AccountId,
                    AccountCode = account.Code,
                    AccountLabel = account.Label,
                    line.AllocatedAmount
                }
            };
        }

        // Update a Budget Line
        public async Task<object> UpdateLineAsync(int budgetId, int lineId, UpdateBudgetLineDTO dto)
        {
            var budget = await _db.Budgets
                .Include(b => b.Lines)
                .FirstOrDefaultAsync(b => b.Id == budgetId)
                    ?? throw new KeyNotFoundException("Budget not found.");

            if (budget.IsApproved)
                throw new InvalidOperationException(
                    "Cannot modify lines of an approved budget.");

            var line = budget.Lines.FirstOrDefault(l => l.Id == lineId)
                ?? throw new KeyNotFoundException("Budget line not found.");

            // New allocation must not be less than already consumed
            if (dto.AllocatedAmount < line.ConsumedAmount)
                throw new ArgumentException(
                    $"Allocated amount ({dto.AllocatedAmount:F3}) cannot be less than " +
                    $"already consumed amount ({line.ConsumedAmount:F3}).");

            // Check total lines still within budget
            var otherLinesTotal = budget.Lines
                .Where(l => l.Id != lineId)
                .Sum(l => l.AllocatedAmount);

            if (otherLinesTotal + dto.AllocatedAmount > budget.TotalAmount)
                throw new ArgumentException(
                    $"Update would exceed total budget amount of {budget.TotalAmount:F3}.");

            line.AllocatedAmount = dto.AllocatedAmount;
            line.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Budget line updated.",
                data = new
                {
                    line.Id,
                    line.AllocatedAmount,
                    line.ConsumedAmount,
                    line.RemainingAmount,
                    line.ConsumptionRate
                }
            };
        }

        // Delete a Budget Line
        public async Task<object> DeleteLineAsync(int budgetId, int lineId)
        {
            var budget = await _db.Budgets
                .Include(b => b.Lines)
                .FirstOrDefaultAsync(b => b.Id == budgetId)
                    ?? throw new KeyNotFoundException("Budget not found.");

            if (budget.IsApproved)
                throw new InvalidOperationException(
                    "Cannot delete lines from an approved budget.");

            var line = budget.Lines.FirstOrDefault(l => l.Id == lineId)
                ?? throw new KeyNotFoundException("Budget line not found.");

            if (line.ConsumedAmount > 0)
                throw new InvalidOperationException(
                    "Cannot delete a budget line that has consumption recorded.");

            _db.BudgetLines.Remove(line);
            await _db.SaveChangesAsync();

            // success response
            return new { 
                success = true, 
                message = "Budget line deleted." 
            };
        }

        // UPDATE CONSUMPTION (called from JournalEntryService on post)
        public async Task UpdateConsumptionAsync(int accountId, decimal debitAmount, decimal creditAmount)
        {
            var currentYear = DateTime.UtcNow.Year;

            // Find all approved budget lines for this account in the current fiscal year
            var budgetLines = await _db.BudgetLines
                .Include(l => l.Budget)
                    .ThenInclude(b => b.Alerts)
                .Where(l =>
                    l.AccountId == accountId &&
                    l.Budget.IsApproved &&
                    l.Budget.FiscalYear == currentYear)
                .ToListAsync();

            if (budgetLines.Count == 0) return;

            // Net consumption: expenses increase on debit, revenues on credit
            // For simplicity we track the larger of the two as consumption
            var netConsumption = debitAmount - creditAmount;

            foreach (var line in budgetLines)
            {
                line.ConsumedAmount = Math.Max(0, line.ConsumedAmount + netConsumption);
                line.UpdatedAt = DateTime.UtcNow;

                // Check and fire alerts
                await CheckAndFireAlertsAsync(line);
            }

            await _db.SaveChangesAsync();
        }

        // Mark an Alert as Acknowledged
        public async Task<object> AcknowledgeAlertAsync(int budgetId, int alertId)
        {
            var alert = await _db.BudgetAlerts
                .FirstOrDefaultAsync(a => a.Id == alertId && a.BudgetId == budgetId)
                    ?? throw new KeyNotFoundException("Alert not found.");

            if (alert.IsAcknowledged)
                throw new InvalidOperationException("Alert is already acknowledged.");

            alert.IsAcknowledged = true;
            alert.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // success response
            return new { 
                success = true, 
                message = "Alert acknowledged." 
            };
        }

        // PRIVATE: CHECK AND FIRE ALERTS
        private async Task CheckAndFireAlertsAsync(BudgetLine line)
        {
            if (line.AllocatedAmount == 0) return;

            var rate = line.ConsumedAmount / line.AllocatedAmount * 100;

            var thresholds = new[]
            {
                BudgetAlertPercentage.Eighty,
                BudgetAlertPercentage.NinetyFive,
                BudgetAlertPercentage.Hundred
            };

            foreach (var threshold in thresholds)
            {
                if (rate < (int)threshold) continue;

                // Only fire once per threshold — check if alert already exists
                var alreadyFired = line.Budget.Alerts.Any(a =>
                    a.Percentage == threshold && !a.IsAcknowledged);

                if (alreadyFired) continue;

                // Create alert record
                var alert = new BudgetAlert
                {
                    BudgetId = line.BudgetId,
                    Percentage = threshold,
                    TriggeredAt = DateTime.UtcNow,
                    IsAcknowledged = false,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                };

                _db.BudgetAlerts.Add(alert);

                // Fire and forget email — don't block the journal entry posting
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await SendBudgetAlertEmailAsync(line, threshold, rate);
                    }
                    catch { /* logged inside */ }
                });
            }
        }

        private async Task SendBudgetAlertEmailAsync(
            BudgetLine line,
            BudgetAlertPercentage threshold,
            decimal rate)
        {
            // Fetch finance managers to notify
            var financeManagers = await _db.Users
                .Include(u => u.Employee)
                .Where(u => u.Role.Name == "FinanceDirector" || u.Role.Name == "Admin")
                .Select(u => new {
                    u.Email,
                    DisplayName = u.Employee != null
                        ? u.Employee.PositionTitle + " " + u.FirstName + " " + u.LastName
                        : u.FirstName + " " + u.LastName
                })
                .ToListAsync();

            var thresholdPercent = (int)threshold;
            var subject = $"⚠️ Budget Alert — {thresholdPercent}% consumed: {line.Budget.Name}";

            var body = $"""
                <html>
                <body style="font-family: Arial, sans-serif; color: #333;">
                    <h2 style="color: {(thresholdPercent == 100 ? "#DC2626" : "#D97706")};">
                        Budget Alert — {thresholdPercent}% Threshold Reached
                    </h2>
                    <p>The following budget line has reached <strong>{thresholdPercent}%</strong> consumption:</p>
                    <table style="border-collapse: collapse; width: 100%;">
                        <tr>
                            <td style="padding: 8px; border: 1px solid #ddd;"><strong>Budget</strong></td>
                            <td style="padding: 8px; border: 1px solid #ddd;">{line.Budget.Name}</td>
                        </tr>
                        <tr>
                            <td style="padding: 8px; border: 1px solid #ddd;"><strong>Fiscal Year</strong></td>
                            <td style="padding: 8px; border: 1px solid #ddd;">{line.Budget.FiscalYear}</td>
                        </tr>
                        <tr>
                            <td style="padding: 8px; border: 1px solid #ddd;"><strong>Allocated</strong></td>
                            <td style="padding: 8px; border: 1px solid #ddd;">{line.AllocatedAmount:F3} TND</td>
                        </tr>
                        <tr>
                            <td style="padding: 8px; border: 1px solid #ddd;"><strong>Consumed</strong></td>
                            <td style="padding: 8px; border: 1px solid #ddd;">{line.ConsumedAmount:F3} TND</td>
                        </tr>
                        <tr>
                            <td style="padding: 8px; border: 1px solid #ddd;"><strong>Remaining</strong></td>
                            <td style="padding: 8px; border: 1px solid #ddd;">{line.RemainingAmount:F3} TND</td>
                        </tr>
                        <tr>
                            <td style="padding: 8px; border: 1px solid #ddd;"><strong>Rate</strong></td>
                            <td style="padding: 8px; border: 1px solid #ddd;">{rate:F2}%</td>
                        </tr>
                    </table>
                    <p style="margin-top: 16px; font-size: 13px; color: #888;">
                        Please review and take action if necessary.
                    </p>
                </body>
                </html>
            """;

            foreach (var manager in financeManagers)
                await _emailService.SendEmailAsync(manager.Email, subject, body);
        }
    }
}