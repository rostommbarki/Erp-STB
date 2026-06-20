using ERP_Platform_API.Application.DTOs.HR.Payroll;
using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Domain.Entities.HR;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.HR
{
    public class PayrollRuleService(AppDbContext db) : IPayrollRuleService
    {
        private readonly AppDbContext _db = db;

        public async Task<IEnumerable<PayrollRuleResponseDTO>> GetAllAsync()
        {
            var rules = await _db.PayrollRules
                .OrderBy(r => r.DisplayOrder)
                .ToListAsync();

            return rules.Select(MapToDTO);
        }

        public async Task<IEnumerable<PayrollRuleResponseDTO>> GetByCategoryAsync(PayrollRuleCategory category)
        {
            var rules = await _db.PayrollRules
                .Where(r => r.Category == category)
                .OrderBy(r => r.DisplayOrder)
                .ToListAsync();

            return rules.Select(MapToDTO);
        }

        public async Task<PayrollRuleResponseDTO> GetByCodeAsync(string code)
        {
            var rule = await _db.PayrollRules
                .FirstOrDefaultAsync(r => r.Code == code)
                ?? throw new KeyNotFoundException($"Rule with code {code} not found.");

            return MapToDTO(rule);
        }

        public async Task<object> UpdateRuleAsync(int ruleId, UpdatePayrollRuleDTO dto)
        {
            var rule = await _db.PayrollRules.FindAsync(ruleId)
                ?? throw new KeyNotFoundException($"Rule {ruleId} not found.");

            if (dto.Value.HasValue) rule.Value = dto.Value.Value;
            if (dto.MinThreshold.HasValue) rule.MinThreshold = dto.MinThreshold;
            if (dto.MaxThreshold.HasValue) rule.MaxThreshold = dto.MaxThreshold;
            if (dto.Ceiling.HasValue) rule.Ceiling = dto.Ceiling;
            if (dto.EffectiveFrom.HasValue) rule.EffectiveFrom = dto.EffectiveFrom.Value;
            if (dto.EffectiveTo.HasValue) rule.EffectiveTo = dto.EffectiveTo;
            if (dto.IsActive.HasValue) rule.IsActive = dto.IsActive.Value;
            if (dto.Description != null) rule.Description = dto.Description;

            rule.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            return new
            {
                success = true,
                message = "Payroll rule updated successfully",
                data = MapToDTO(rule)
            };
        }

        public async Task<Dictionary<string, PayrollRuleResponseDTO>> GetActiveRulesSnapshotAsync()
        {
            var now = DateTime.UtcNow;
            var rules = await _db.PayrollRules
                .Where(r => r.IsActive && r.EffectiveFrom <= now && (r.EffectiveTo == null || r.EffectiveTo >= now))
                .ToListAsync();

            return rules.ToDictionary(r => r.Code, MapToDTO);
        }

        private static PayrollRuleResponseDTO MapToDTO(PayrollRule rule)
        {
            return new PayrollRuleResponseDTO
            {
                Id = rule.Id,
                Code = rule.Code,
                Name = rule.Name,
                Category = rule.Category.ToString(),
                Value = rule.Value,
                MinThreshold = rule.MinThreshold,
                MaxThreshold = rule.MaxThreshold,
                Ceiling = rule.Ceiling,
                EffectiveFrom = rule.EffectiveFrom,
                EffectiveTo = rule.EffectiveTo,
                IsActive = rule.IsActive,
                Description = rule.Description,
                DisplayOrder = rule.DisplayOrder
            };
        }
    }
}
