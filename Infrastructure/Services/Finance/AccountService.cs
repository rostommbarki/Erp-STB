using System.Text;
using ERP_Platform_API.Application.DTOs.Finance;
using ERP_Platform_API.Application.Enums.Finance;
using ERP_Platform_API.Application.Interfaces.Finance;
using ERP_Platform_API.Domain.Entities.Finance;
using ERP_Platform_API.Infrastructure.Data;
using ERP_Platform_API.Infrastructure.Helpers;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.Finance
{
    public class AccountService(AppDbContext db): IAccountService 
    {
        private readonly AppDbContext _db = db;

        // Create an Account
        public async Task<object> CreateAsync(CreateAccountDTO dto)
        {
            // Check account plan exists
            var accountPlan = await _db.AccountPlans.FindAsync(dto.AccountPlanId)
                ?? throw new KeyNotFoundException("Account plan not found.");

            // Check account code is unique within the same plan
            var codeExists = await _db.Accounts
                .AnyAsync(a => a.AccountPlanId == dto.AccountPlanId && a.Code == dto.Code);

            if (codeExists)
                throw new InvalidOperationException($"Account code '{dto.Code}' already exists in this plan.");

            // If a parent is specified, validate it exists and belongs to the same plan
            if (dto.ParentId.HasValue)
            {
                var parent = await _db.Accounts
                    .FirstOrDefaultAsync(a => a.Id == dto.ParentId && a.AccountPlanId == dto.AccountPlanId)
                        ?? throw new KeyNotFoundException("Parent account not found in this plan.");

                // A parent account cannot be a leaf — mark it as group account
                if (parent.IsLeaf)
                {
                    parent.IsLeaf = false;
                    parent.UpdatedAt = DateTime.UtcNow;
                }
            }

            // Build account
            var account = new Account
            {
                AccountPlanId = dto.AccountPlanId,
                Code = dto.Code.Trim(),
                Label = dto.Label.Trim(),
                Class = dto.Class,
                Type = dto.Type,
                Nature = dto.Nature,
                ParentId = dto.ParentId,
                IsLeaf = true, // new accounts are always leaves until a child is added under them
                IsActive = dto.IsActive ?? true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

            _db.Accounts.Add(account);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Account created successfully",
                data = new
                {
                    account.Id,
                    account.AccountPlanId,
                    account.Code,
                    account.Label,
                    Class = account.Class.ToString(),
                    Type = account.Type.ToString(),
                    Nature = account.Nature.ToString(),
                    account.ParentId,
                    account.IsLeaf,
                    account.IsActive
                }
            };
        }

        // Get all Accounts by their Account Plan ID
        public async Task<object> GetAccountsByPlanIdAsync(int accountPlanId, bool asTree = false)
        {
            // Verify the plan exists
            var planExists = await _db.AccountPlans.AnyAsync(p => p.Id == accountPlanId);
            if (!planExists)
                throw new KeyNotFoundException("Account plan not found.");

            var accounts = await _db.Accounts
                .AsNoTracking()
                .Where(a => a.AccountPlanId == accountPlanId)
                .OrderBy(a => a.Code)
                .Select(a => new AccountFlatDTO
                {
                    Id = a.Id,
                    Code = a.Code,
                    Label = a.Label,
                    Class = a.Class.ToString(),
                    Type = a.Type.ToString(),
                    Nature = a.Nature.ToString(),
                    ParentId = a.ParentId,
                    IsLeaf = a.IsLeaf,
                    IsActive = a.IsActive
                })
                .ToListAsync();

            if (!asTree)
                return new { 
                    success = true, 
                    total = accounts.Count, 
                    data = accounts 
                };

            // Build tree — group children under their parents in memory
            var lookup = accounts.ToLookup(a => a.ParentId);
            var tree = AccountHelper.BuildTree(lookup, null);

            // success response
            return new { 
                success = true,
                data = tree 
            };
        }

        // Update an Account
        public async Task<object> UpdateAsync(int id, UpdateAccountDTO dto)
        {
            // Find the account
            var account = await _db.Accounts.FindAsync(id)
                ?? throw new KeyNotFoundException("Account not found");

            // If code is being changed, check it's still unique within the same plan
            if (dto.Code != null && dto.Code.Trim() != account.Code)
            {
                var codeExists = await _db.Accounts
                    .AnyAsync(a => a.AccountPlanId == account.AccountPlanId
                                && a.Code == dto.Code.Trim()
                                && a.Id != id);

                if (codeExists)
                    throw new InvalidOperationException($"Account code '{dto.Code}' already exists in this plan.");
            }

            // If parent is being changed, validate the new parent
            if (dto.ParentId.HasValue && dto.ParentId != account.ParentId)
            {
                // Cannot set itself as its own parent
                if (dto.ParentId == id)
                    throw new InvalidOperationException("An account cannot be its own parent.");

                // Cannot set one of its own children as parent — prevents circular hierarchy
                var isDescendant = await IsDescendantAsync(dto.ParentId.Value, id);
                if (isDescendant)
                    throw new InvalidOperationException("Cannot set a child account as parent");

                var newParent = await _db.Accounts
                    .FirstOrDefaultAsync(a => a.Id == dto.ParentId && a.AccountPlanId == account.AccountPlanId)
                        ?? throw new KeyNotFoundException("Parent account not found in this plan.");

                // Mark new parent as non-leaf since it now has a child
                if (newParent.IsLeaf)
                {
                    newParent.IsLeaf = false;
                    newParent.UpdatedAt = DateTime.UtcNow;
                }

                // Re-evaluate old parent — if it has no other children left, restore it to leaf
                if (account.ParentId.HasValue)
                {
                    var oldParentHasOtherChildren = await _db.Accounts
                        .AnyAsync(a => a.ParentId == account.ParentId && a.Id != id);

                    if (!oldParentHasOtherChildren)
                    {
                        var oldParent = await _db.Accounts.FindAsync(account.ParentId);
                        if (oldParent != null)
                        {
                            oldParent.IsLeaf = true;
                            oldParent.UpdatedAt = DateTime.UtcNow;
                        }
                    }
                }
            }

            // Apply updates — only fields that were provided
            if (dto.Code != null) account.Code = dto.Code.Trim();
            if (dto.Label != null) account.Label = dto.Label.Trim();
            if (dto.Class.HasValue) account.Class = dto.Class.Value;
            if (dto.Type.HasValue) account.Type = dto.Type.Value;
            if (dto.Nature.HasValue) account.Nature = dto.Nature.Value;
            if (dto.ParentId.HasValue) account.ParentId = dto.ParentId.Value;
            if (dto.IsActive.HasValue) account.IsActive = dto.IsActive.Value;
            account.UpdatedAt = DateTime.UtcNow;

            // save changes to DB
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Account updated successfully.",
                data = new
                {
                    account.Id,
                }
            };
        }

        // Get an Account by ID
        public async Task<object> GetByIdAsync(int id)
        {
            var account = await _db.Accounts
                .AsNoTracking()
                .Where(a => a.Id == id)
                .Select(a => new
                {
                    a.Id,
                    a.AccountPlanId,
                    AccountPlanName = a.AccountPlan.Name,
                    a.Code,
                    a.Label,
                    Class = a.Class.ToString(),
                    Type = a.Type.ToString(),
                    Nature = a.Nature.ToString(),
                    a.ParentId,
                    ParentCode = a.Parent != null ? a.Parent.Code : null,
                    ParentLabel = a.Parent != null ? a.Parent.Label : null,
                    a.IsLeaf,
                    a.IsActive,
                    a.CreatedAt,
                    a.UpdatedAt,
                    Children = a.Children
                        .OrderBy(c => c.Code)
                        .Select(c => new
                        {
                            c.Id,
                            c.Code,
                            c.Label,
                            c.IsLeaf,
                            c.IsActive
                        })
                })
                .FirstOrDefaultAsync()
                    ?? throw new KeyNotFoundException("Account not found.");

            // success response
            return new { 
                success = true, 
                data = account 
            };
        }

        // Delete an Account by ID
        public async Task<object> DeleteAsync(int id)
        {
            // Find the account — include children check in same query
            var account = await _db.Accounts
                .Include(a => a.Children)
                .Include(a => a.JournalEntryLines)
                .FirstOrDefaultAsync(a => a.Id == id)
                    ?? throw new KeyNotFoundException("Account not found.");

            // Cannot delete a parent account — delete children first
            if (account.Children.Count != 0)
                throw new InvalidOperationException(
                    $"Cannot delete account '{account.Code}' because it has {account.Children.Count} child account(s). Remove or reassign them first.");

            // Cannot delete an account that has journal entries — accounting integrity
            if (account.JournalEntryLines.Count != 0)
                throw new InvalidOperationException(
                    $"Cannot delete account '{account.Code}' because it has {account.JournalEntryLines.Count} journal entry line(s) attached to it.");

            // If it had a parent, re-evaluate parent's IsLeaf flag
            if (account.ParentId.HasValue)
            {
                var parentHasOtherChildren = await _db.Accounts
                    .AnyAsync(a => a.ParentId == account.ParentId && a.Id != id);

                if (!parentHasOtherChildren)
                {
                    var parent = await _db.Accounts.FindAsync(account.ParentId);
                    if (parent != null)
                    {
                        parent.IsLeaf = true;
                        parent.UpdatedAt = DateTime.UtcNow;
                    }
                }
            }

            _db.Accounts.Remove(account);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = $"Account '{account.Code} — {account.Label}' deleted successfully."
            };
        }


        // Import Accounts using CSV
        public async Task<IEnumerable<AccountResponseDTO>>  ImportAccountsFromCsvAsync(int planId, Stream csvStream)
        {
            if (!await _db.AccountPlans.AnyAsync(p => p.Id == planId))
                throw new KeyNotFoundException("Account plan not found");

            using var reader = new StreamReader(csvStream, Encoding.UTF8);
            var created = new List<Account>();
            var lineNum = 0;

            while (await reader.ReadLineAsync() is { } line)
            {
                lineNum++;
                if (lineNum == 1) continue; // Skip header

                var parts = line.Split(';');
                if (parts.Length < 3) continue;

                var code = parts[0].Trim();
                var label = parts[1].Trim();
                var parentCode = parts.Length > 2 ? parts[2].Trim() : null;

                if (await _db.Accounts.AnyAsync(a => a.AccountPlanId == planId && a.Code == code))
                    continue; // Skip if it already exists

                int? parentId = null;
                if (!string.IsNullOrEmpty(parentCode))
                {
                    var parent = await _db.Accounts
                            .FirstOrDefaultAsync(a => a.AccountPlanId == planId 
                                            && a.Code == parentCode);
                    parentId = parent?.Id;
                }

                // Déterminer la classe depuis le premier chiffre du code
                var classDigit = int.Parse(code[..1]);
                var accountClass = (AccountClass)classDigit;
                var accountType = classDigit switch
                {
                    1 => AccountType.Equity,
                    2 => AccountType.Asset,
                    3 => AccountType.Asset,
                    4 => AccountType.Liability,
                    5 => AccountType.Asset,
                    6 => AccountType.Expense,
                    7 => AccountType.Revenue,
                    _ => AccountType.Asset
                };
                var nature = classDigit <= 5 ? AccountNature.Debit : (classDigit == 6 ? AccountNature.Debit : AccountNature.Credit);

                var account = new Account
                {
                    AccountPlanId = planId,
                    Code = code,
                    Label = label,
                    Class = accountClass,
                    Type = accountType,
                    Nature = nature,
                    ParentId = parentId,
                    IsLeaf = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _db.Accounts.Add(account);
                created.Add(account);
            }

            await _db.SaveChangesAsync();

            // success response
            return created.Select(a => MapAccountToDTO(a, 0));
        }


        // Export CSV
        public async Task<byte[]> ExportAccountsToCsvAsync(int planId)
        {
            var accounts = await _db.Accounts
                .Include(a => a.Parent)
                .Where(a => a.AccountPlanId == planId)
                .OrderBy(a => a.Code)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Code;Libellé;CodeParent;Classe;Type;Nature;Actif");
            foreach (var a in accounts)
            {
                sb.AppendLine($"{a.Code};{a.Label};{a.Parent?.Code ?? ""};{a.Class};{a.Type};{a.Nature};{a.IsActive}");
            }
            return Encoding.UTF8.GetBytes(sb.ToString());
        }

        // Walks up the ancestor chain of candidateParentId to check if targetId
        // appears anywhere — detects circular references before they're saved
        private async Task<bool> IsDescendantAsync(int candidateParentId, int targetId)
        {
            var current = candidateParentId;

            while (true)
            {
                var parent = await _db.Accounts
                    .AsNoTracking()
                    .Where(a => a.Id == current)
                    .Select(a => new { a.Id, a.ParentId })
                    .FirstOrDefaultAsync();

                if (parent == null) return false;
                if (parent.Id == targetId) return true;
                if (parent.ParentId == null) return false;

                current = parent.ParentId.Value;
            }
        }

        private static AccountResponseDTO MapAccountToDTO(Account a, decimal balance) => new()
        {
            Id = a.Id, 
            AccountPlanId = a.AccountPlanId, 
            Code = a.Code, 
            Label = a.Label,
            Class = a.Class.ToString(), 
            Type = a.Type.ToString(), 
            Nature = a.Nature.ToString(),
            IsLeaf = a.IsLeaf, 
            IsActive = a.IsActive, 
            ParentId = a.ParentId,
            ParentCode = a.Parent?.Code, 
            Balance = balance
        };
    }
}