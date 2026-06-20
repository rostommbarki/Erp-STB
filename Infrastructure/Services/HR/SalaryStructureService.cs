using ERP_Platform_API.Application.DTOs.HR.Salary;
using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Application.Interfaces.Payroll;
using ERP_Platform_API.Domain.Entities.HR;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.HR
{
    public class SalaryStructureService(AppDbContext db, ICnssCalculator cnssCalculator, IIrppCalculator irppCalculator, IPayrollRuleService payrollRuleService) : ISalaryStructureService
    {
        private readonly AppDbContext _db = db;
        private readonly ICnssCalculator _cnssCalculator = cnssCalculator;
        private readonly IIrppCalculator _irppCalculator = irppCalculator;
        private readonly IPayrollRuleService _payrollRuleService = payrollRuleService;

        // ═══════════════════════════════════════════════════════════════════
        //  STRUCTURES
        // ═══════════════════════════════════════════════════════════════════

        public async Task<object> CreateStructureAsync(SalaryStructureCreateDTO dto)
        {
            var exists = await _db.Set<SalaryStructure>().AnyAsync(s => s.Name.ToLower() == dto.Name.ToLower().Trim());
            if (exists)
                throw new InvalidOperationException($"Salary structure '{dto.Name}' already exists.");

            var structure = new SalaryStructure
            {
                Name = dto.Name.Trim(),
                Description = dto.Description?.Trim(),
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.Set<SalaryStructure>().Add(structure);
            await _db.SaveChangesAsync();

            return new { success = true, message = "Salary structure created successfully", data = new { structure.Id } };
        }

        public async Task<IEnumerable<SalaryStructureResponseDTO>> GetAllStructuresAsync()
        {
            var structures = await _db.Set<SalaryStructure>()
                .Include(s => s.Components)
                .Include(s => s.Contracts)
                .OrderBy(s => s.Name)
                .ToListAsync();

            return structures.Select(MapToDTO);
        }

        public async Task<SalaryStructureResponseDTO> GetStructureByIdAsync(int id)
        {
            var structure = await _db.Set<SalaryStructure>()
                .Include(s => s.Components)
                .Include(s => s.Contracts)
                .FirstOrDefaultAsync(s => s.Id == id)
                ?? throw new KeyNotFoundException($"Salary structure {id} not found.");

            return MapToDTO(structure);
        }

        public async Task<object> UpdateStructureAsync(int id, SalaryStructureUpdateDTO dto)
        {
            var structure = await _db.Set<SalaryStructure>().FindAsync(id)
                ?? throw new KeyNotFoundException($"Salary structure {id} not found.");

            if (dto.Name != null)
            {
                var exists = await _db.Set<SalaryStructure>().AnyAsync(s => s.Id != id && s.Name.ToLower() == dto.Name.ToLower().Trim());
                if (exists)
                    throw new InvalidOperationException($"Salary structure '{dto.Name}' already exists.");
                structure.Name = dto.Name.Trim();
            }

            if (dto.Description != null) structure.Description = dto.Description.Trim();
            if (dto.IsActive.HasValue) structure.IsActive = dto.IsActive.Value;

            structure.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return new { success = true, message = "Salary structure updated successfully" };
        }

        public async Task<object> DeleteStructureAsync(int id)
        {
            var structure = await _db.Set<SalaryStructure>()
                .Include(s => s.Contracts)
                .FirstOrDefaultAsync(s => s.Id == id)
                ?? throw new KeyNotFoundException($"Salary structure {id} not found.");

            if (structure.Contracts.Any())
                throw new InvalidOperationException("Cannot delete a salary structure that is linked to employee contracts. Deactivate it instead.");

            _db.Set<SalaryStructure>().Remove(structure);
            await _db.SaveChangesAsync();

            return new { success = true, message = "Salary structure deleted successfully" };
        }

        // ═══════════════════════════════════════════════════════════════════
        //  COMPONENTS
        // ═══════════════════════════════════════════════════════════════════

        public async Task<object> AddComponentAsync(int structureId, SalaryComponentCreateDTO dto)
        {
            var structure = await _db.Set<SalaryStructure>().FindAsync(structureId)
                ?? throw new KeyNotFoundException($"Salary structure {structureId} not found.");

            var component = new SalaryComponent
            {
                SalaryStructureId = structureId,
                Name = dto.Name.Trim(),
                Type = dto.Type,
                Category = dto.Category,
                Method = dto.Method,
                Amount = dto.Amount,
                IsTaxable = dto.IsTaxable,
                IsSubjectToCnss = dto.IsSubjectToCnss,
                DisplayOrder = dto.DisplayOrder,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.Set<SalaryComponent>().Add(component);
            await _db.SaveChangesAsync();

            return new { success = true, message = "Component added successfully", data = new { component.Id } };
        }

        public async Task<object> UpdateComponentAsync(int structureId, int componentId, SalaryComponentUpdateDTO dto)
        {
            var component = await _db.Set<SalaryComponent>()
                .FirstOrDefaultAsync(c => c.Id == componentId && c.SalaryStructureId == structureId)
                ?? throw new KeyNotFoundException($"Component {componentId} not found in structure {structureId}.");

            if (dto.Name != null) component.Name = dto.Name.Trim();
            if (dto.Type.HasValue) component.Type = dto.Type.Value;
            if (dto.Category.HasValue) component.Category = dto.Category.Value;
            if (dto.Method.HasValue) component.Method = dto.Method.Value;
            if (dto.Amount.HasValue) component.Amount = dto.Amount.Value;
            if (dto.IsTaxable.HasValue) component.IsTaxable = dto.IsTaxable.Value;
            if (dto.IsSubjectToCnss.HasValue) component.IsSubjectToCnss = dto.IsSubjectToCnss.Value;
            if (dto.DisplayOrder.HasValue) component.DisplayOrder = dto.DisplayOrder.Value;

            component.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return new { success = true, message = "Component updated successfully" };
        }

        public async Task<object> DeleteComponentAsync(int structureId, int componentId)
        {
            var component = await _db.Set<SalaryComponent>()
                .FirstOrDefaultAsync(c => c.Id == componentId && c.SalaryStructureId == structureId)
                ?? throw new KeyNotFoundException($"Component {componentId} not found in structure {structureId}.");

            _db.Set<SalaryComponent>().Remove(component);
            await _db.SaveChangesAsync();

            return new { success = true, message = "Component deleted successfully" };
        }

        // ═══════════════════════════════════════════════════════════════════
        //  SIMULATION
        // ═══════════════════════════════════════════════════════════════════

        public async Task<SalarySimulationResponseDTO> SimulateSalaryAsync(int structureId, decimal baseSalary)
        {
            var structure = await _db.Set<SalaryStructure>()
                .Include(s => s.Components)
                .FirstOrDefaultAsync(s => s.Id == structureId)
                ?? throw new KeyNotFoundException($"Salary structure {structureId} not found.");

            var simulation = new SalarySimulationResponseDTO { BaseSalary = baseSalary };
            decimal grossSalary = baseSalary;
            decimal cnssBase = baseSalary;

            // 1. Calculer les composants
            var sortedComponents = structure.Components.OrderBy(c => c.DisplayOrder).ToList();
            
            foreach (var comp in sortedComponents)
            {
                decimal amount = 0m;
                switch (comp.Method)
                {
                    case CalculationMethod.FixedAmount:
                        amount = comp.Amount;
                        break;
                    case CalculationMethod.PercentOfBase:
                        amount = baseSalary * (comp.Amount / 100m);
                        break;
                    case CalculationMethod.PercentOfGross:
                        // Cela devient un peu circulaire si d'autres composants s'ajoutent après,
                        // mais on calcule sur le grossSalary *actuel*.
                        amount = grossSalary * (comp.Amount / 100m);
                        break;
                }

                simulation.CalculatedComponents.Add(new CalculatedComponentDTO
                {
                    Name = comp.Name,
                    Type = comp.Type.ToString(),
                    CalculatedAmount = amount,
                    IsTaxable = comp.IsTaxable,
                    IsSubjectToCnss = comp.IsSubjectToCnss
                });

                if (comp.Type == SalaryComponentType.Earning)
                {
                    simulation.TotalEarnings += amount;
                    grossSalary += amount;
                    if (comp.IsSubjectToCnss) cnssBase += amount;
                }
                else // Deduction
                {
                    simulation.TotalDeductions += amount;
                    grossSalary -= amount; // On le retire du brut pour cet exemple
                }
            }

            simulation.GrossSalary = grossSalary;

            var activeRules = await _payrollRuleService.GetActiveRulesSnapshotAsync();

            // 2. Estimer les charges (CNSS & IRPP) - on simule comme si l'employé était célibataire sans enfants
            var (cnssEmployee, _) = _cnssCalculator.Calculate(cnssBase, activeRules);
            simulation.EstimatedCnss = cnssEmployee;

            // Déduction pro (10% plafonné à 2000/an)
            var profDeductionRate = activeRules.ContainsKey("PROF_DEDUCTION") ? activeRules["PROF_DEDUCTION"].Value : 0.10m;
            var profDeductionCap = activeRules.ContainsKey("PROF_DEDUCTION") && activeRules["PROF_DEDUCTION"].Ceiling.HasValue 
                ? activeRules["PROF_DEDUCTION"].Ceiling.Value 
                : 2000m;

            decimal profDeduction = Math.Min(grossSalary * profDeductionRate, profDeductionCap / 12m);
            decimal taxable = grossSalary - cnssEmployee - profDeduction;
            
            // Pour être précis, on devrait exclure les primes non imposables
            var nonTaxableEarnings = simulation.CalculatedComponents
                .Where(c => c.Type == SalaryComponentType.Earning.ToString() && !c.IsTaxable)
                .Sum(c => c.CalculatedAmount);
            
            taxable -= nonTaxableEarnings;
            if (taxable < 0) taxable = 0;

            simulation.EstimatedTaxable = taxable;
            simulation.EstimatedIrpp = _irppCalculator.CalculateMonthly(taxable, 0, activeRules); // 0 = pas de déductions familiales

            simulation.EstimatedNetSalary = grossSalary - simulation.EstimatedCnss - simulation.EstimatedIrpp;

            return simulation;
        }

        // ═══════════════════════════════════════════════════════════════════
        //  HELPERS
        // ═══════════════════════════════════════════════════════════════════

        private static SalaryStructureResponseDTO MapToDTO(SalaryStructure s) => new()
        {
            Id = s.Id,
            Name = s.Name,
            Description = s.Description,
            IsActive = s.IsActive,
            ComponentsCount = s.Components?.Count ?? 0,
            ContractsCount = s.Contracts?.Count ?? 0,
            Components = s.Components?.OrderBy(c => c.DisplayOrder).Select(MapComponentToDTO).ToList() ?? [],
            CreatedAt = s.CreatedAt
        };

        private static SalaryComponentResponseDTO MapComponentToDTO(SalaryComponent c) => new()
        {
            Id = c.Id,
            SalaryStructureId = c.SalaryStructureId,
            Name = c.Name,
            Type = c.Type.ToString(),
            Category = c.Category.ToString(),
            Method = c.Method.ToString(),
            Amount = c.Amount,
            IsTaxable = c.IsTaxable,
            IsSubjectToCnss = c.IsSubjectToCnss,
            DisplayOrder = c.DisplayOrder
        };
    }
}
