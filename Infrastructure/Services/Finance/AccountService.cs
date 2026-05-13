using ERP_Platform_API.Application.DTOs.Finance;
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

        // Get all Accounts
        public async Task<object> GetAllAsync(int accountPlanId, bool asTree = false)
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
                return new { success = true, total = accounts.Count, data = accounts };

            // Build tree — group children under their parents in memory
            var lookup = accounts.ToLookup(a => a.ParentId);
            var tree = AccountHelper.BuildTree(lookup, null);

            return new { 
                success = true,
                data = tree 
            };
        }
    }
}