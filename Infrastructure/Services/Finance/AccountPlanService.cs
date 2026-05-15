using ERP_Platform_API.Application.DTOs.Finance;
using ERP_Platform_API.Application.Interfaces.Finance;
using ERP_Platform_API.Domain.Entities.Finance;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.Finance
{
    public class AccountPlanService(AppDbContext db): IAccountPlanService
    {
        private readonly AppDbContext _db = db;

        // Create an Account plan
        public async Task<object> CreateAsync(CreateAccountPlanDTO dto)
        {
            var plan = new AccountPlan
            {
                Name = dto.Name,
                Standard = dto.Standard,
                IsActive = dto.IsActive ?? true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.AccountPlans.Add(plan);
            await _db.SaveChangesAsync();

            // success response
            return new {
                success = true,
                message = "Account plan created successfully"
            };
        }

        // Update an existing Account plan
        public async Task<object> UpdateAsync(int AccountPlanId, UpdateAccountPlanDTO dto)
        {
            var accountPlan = await _db.AccountPlans.FindAsync(AccountPlanId) ?? 
                throw new KeyNotFoundException("Account plan to update not found");

            // update fields
            if (dto.Name != null) accountPlan.Name = dto.Name;
            if (dto.Standard.HasValue) accountPlan.Standard = dto.Standard.Value;
            if (dto.IsActive.HasValue)  accountPlan.IsActive = dto.IsActive.Value;
            accountPlan.UpdatedAt = DateTime.UtcNow;

            // save changes to database
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Account plan updated successfully",
                data = new
                {
                    AccountPlanId = accountPlan.Id
                }
            };
        }

        // Get all Account plans 
        public async Task<object> GetAllAsync()
        {
            var plans = await _db.AccountPlans
                .AsNoTracking() // disable changes tracking because it's read-only query
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Standard,
                    p.IsActive,
                    p.CreatedAt,
                    p.UpdatedAt
                })
                .ToListAsync();

            // success response
            return new
            {
                success = true,
                data = plans
            };
        }

        // Get account plan by id
        public async Task<object> GetByIdAsync(int id)
        {
            var plan = await _db.AccountPlans
                .AsNoTracking() // disable changes tracking because it's read-only query
                .Where(p => p.Id == id)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Standard,
                    p.IsActive,
                    p.CreatedAt,
                    p.UpdatedAt
                })
                .FirstOrDefaultAsync();

            if (plan == null)
                throw new KeyNotFoundException("Account plan not found");

            // success response
            return new
            {
                success = true,
                data = plan
            };
        }

        // Delete an account plan
        public async Task<object> DeleteAsync(int id)
        {
            var accountPlan = await _db.AccountPlans.FindAsync(id)
                ?? throw new KeyNotFoundException("Account plan not found");

            // if the account plan has accounts then it cannot be deleted
            if (await _db.Accounts.AnyAsync(a => a.AccountPlanId == id))
                throw new InvalidOperationException("Impossible to delete an account plan that contains accounts");
            
            _db.AccountPlans.Remove(accountPlan);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Account plan deleted successfully"
            };
        }
    }
}