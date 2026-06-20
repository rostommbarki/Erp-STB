using ERP_Platform_API.Application.DTOs.Common;
using ERP_Platform_API.Application.DTOs.HR.Contract;
using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Domain.Entities.HR;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.HR
{
    public class ContractService(AppDbContext db) : IContractService
    {
        private readonly AppDbContext _db = db;

        // ═══════════════════════════════════════════════════════════════════
        //  CREATE — crée un nouveau contrat pour un employé
        // ═══════════════════════════════════════════════════════════════════
        public async Task<object> CreateAsync(ContractCreateDTO dto)
        {
            var employee = await _db.Employees
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.Id == dto.EmployeeId)
                ?? throw new KeyNotFoundException($"Employee {dto.EmployeeId} not found.");

            // Vérifier qu'il n'a pas déjà un contrat actif
            var hasActive = await _db.Contracts
                .AnyAsync(c => c.EmployeeId == dto.EmployeeId
                            && c.Status == ContractStatus.Active);

            if (hasActive)
                throw new InvalidOperationException(
                    "Employee already has an active contract. Terminate or renew the existing one first.");

            // CDD doit avoir une date de fin
            if (dto.Type == ContractType.CDD && dto.EndDate == null)
                throw new ArgumentException("End date is required for CDD contracts.");

            var reference = await GenerateReferenceAsync("CTR");

            var contract = new Contract
            {
                EmployeeId = dto.EmployeeId,
                Reference = reference,
                Type = dto.Type,
                Status = ContractStatus.Active,
                StartDate = dto.StartDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                EndDate = dto.EndDate?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                TrialPeriodMonths = dto.TrialPeriodMonths,
                TrialEndDate = dto.TrialPeriodMonths.HasValue
                    ? dto.StartDate.AddMonths(dto.TrialPeriodMonths.Value)
                        .ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
                    : null,
                BaseSalary = dto.BaseSalary,
                WorkSchedule = dto.WorkSchedule?.Trim(),
                Notes = dto.Notes?.Trim(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.Contracts.Add(contract);

            // Synchroniser le salaire de base sur Employee
            employee.BaseSalary = dto.BaseSalary;
            employee.ContractType = dto.Type;
            employee.ContractEndDate = contract.EndDate;

            await _db.SaveChangesAsync();

            return new { success = true, message = "Contract created successfully", data = new { contract.Id, contract.Reference } };
        }

        // ═══════════════════════════════════════════════════════════════════
        //  GET BY ID
        // ═══════════════════════════════════════════════════════════════════
        public async Task<object> GetByIdAsync(int id)
        {
            var contract = await _db.Contracts
                .Include(c => c.Employee).ThenInclude(e => e.User)
                .Include(c => c.Amendments)
                .FirstOrDefaultAsync(c => c.Id == id)
                ?? throw new KeyNotFoundException($"Contract {id} not found.");

            return MapToDTO(contract);
        }

        // ═══════════════════════════════════════════════════════════════════
        //  GET ALL — paginated with filters
        // ═══════════════════════════════════════════════════════════════════
        public async Task<PagedResult<ContractResponseDTO>> GetAllAsync(ContractFilterDTO filter)
        {
            var query = _db.Contracts
                .Include(c => c.Employee).ThenInclude(e => e.User)
                .Include(c => c.Amendments)
                .AsQueryable();

            if (filter.EmployeeId.HasValue)
                query = query.Where(c => c.EmployeeId == filter.EmployeeId.Value);
            if (filter.Status.HasValue)
                query = query.Where(c => c.Status == filter.Status.Value);
            if (filter.Type.HasValue)
                query = query.Where(c => c.Type == filter.Type.Value);

            query = query.OrderByDescending(c => c.StartDate);

            var totalCount = await query.CountAsync();
            var items = await query
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            return new PagedResult<ContractResponseDTO>
            {
                Items = items.Select(MapToDTO).ToList(),
                TotalCount = totalCount,
                PageNumber = filter.PageNumber,
                PageSize = filter.PageSize
            };
        }

        // ═══════════════════════════════════════════════════════════════════
        //  GET BY EMPLOYEE — all contracts for an employee
        // ═══════════════════════════════════════════════════════════════════
        public async Task<IEnumerable<ContractResponseDTO>> GetByEmployeeAsync(int employeeId)
        {
            var contracts = await _db.Contracts
                .Include(c => c.Employee).ThenInclude(e => e.User)
                .Include(c => c.Amendments)
                .Where(c => c.EmployeeId == employeeId)
                .OrderByDescending(c => c.StartDate)
                .ToListAsync();

            return contracts.Select(MapToDTO);
        }

        // ═══════════════════════════════════════════════════════════════════
        //  GET ACTIVE — returns the currently active contract
        // ═══════════════════════════════════════════════════════════════════
        public async Task<ContractResponseDTO?> GetActiveContractAsync(int employeeId)
        {
            var contract = await _db.Contracts
                .Include(c => c.Employee).ThenInclude(e => e.User)
                .Include(c => c.Amendments)
                .FirstOrDefaultAsync(c => c.EmployeeId == employeeId
                                       && c.Status == ContractStatus.Active);

            return contract == null ? null : MapToDTO(contract);
        }

        // ═══════════════════════════════════════════════════════════════════
        //  UPDATE — limited fields on an existing contract
        // ═══════════════════════════════════════════════════════════════════
        public async Task<object> UpdateAsync(int contractId, ContractUpdateDTO dto)
        {
            var contract = await _db.Contracts.FindAsync(contractId)
                ?? throw new KeyNotFoundException($"Contract {contractId} not found.");

            if (dto.EndDate.HasValue)
                contract.EndDate = dto.EndDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            if (dto.WorkSchedule != null)
                contract.WorkSchedule = dto.WorkSchedule.Trim();
            if (dto.Notes != null)
                contract.Notes = dto.Notes.Trim();

            contract.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return new { success = true, message = "Contract updated successfully" };
        }

        // ═══════════════════════════════════════════════════════════════════
        //  RENEW — close old contract, create a new one linked to it
        // ═══════════════════════════════════════════════════════════════════
        public async Task<object> RenewAsync(int contractId, ContractRenewDTO dto)
        {
            var oldContract = await _db.Contracts
                .Include(c => c.Employee)
                .FirstOrDefaultAsync(c => c.Id == contractId)
                ?? throw new KeyNotFoundException($"Contract {contractId} not found.");

            if (oldContract.Status != ContractStatus.Active)
                throw new InvalidOperationException("Only active contracts can be renewed.");

            if (dto.NewType == ContractType.CDD && dto.NewEndDate == null)
                throw new ArgumentException("End date is required for CDD contracts.");

            await using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                // Close the old contract
                oldContract.Status = ContractStatus.Renewed;
                oldContract.EndDate = DateTime.UtcNow;
                oldContract.UpdatedAt = DateTime.UtcNow;

                // Create the new contract
                var reference = await GenerateReferenceAsync("CTR");
                var newContract = new Contract
                {
                    EmployeeId = oldContract.EmployeeId,
                    Reference = reference,
                    Type = dto.NewType,
                    Status = ContractStatus.Active,
                    StartDate = dto.NewStartDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                    EndDate = dto.NewEndDate?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                    TrialPeriodMonths = dto.TrialPeriodMonths,
                    TrialEndDate = dto.TrialPeriodMonths.HasValue
                        ? dto.NewStartDate.AddMonths(dto.TrialPeriodMonths.Value)
                            .ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
                        : null,
                    BaseSalary = dto.NewBaseSalary,
                    WorkSchedule = dto.WorkSchedule?.Trim(),
                    Notes = dto.Notes?.Trim(),
                    PreviousContractId = oldContract.Id,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _db.Contracts.Add(newContract);

                // Sync Employee
                oldContract.Employee.BaseSalary = dto.NewBaseSalary;
                oldContract.Employee.ContractType = dto.NewType;
                oldContract.Employee.ContractEndDate = newContract.EndDate;

                // Track history
                _db.EmployeeHistories.Add(new EmployeeHistory
                {
                    EmployeeId = oldContract.EmployeeId,
                    ChangeType = EmployeeHistoryType.SalaryChange,
                    PreviousValue = oldContract.BaseSalary.ToString("F3"),
                    NewValue = dto.NewBaseSalary.ToString("F3"),
                    EffectiveDate = DateTime.UtcNow,
                    Note = $"Contract renewal: {oldContract.Reference} → {reference}",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });

                await _db.SaveChangesAsync();
                await transaction.CommitAsync();

                return new
                {
                    success = true,
                    message = "Contract renewed successfully",
                    data = new { NewContractId = newContract.Id, newContract.Reference, PreviousContractId = oldContract.Id }
                };
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        //  TERMINATE — end a contract early
        // ═══════════════════════════════════════════════════════════════════
        public async Task<object> TerminateAsync(int contractId, string reason)
        {
            var contract = await _db.Contracts.FindAsync(contractId)
                ?? throw new KeyNotFoundException($"Contract {contractId} not found.");

            if (contract.Status != ContractStatus.Active)
                throw new InvalidOperationException("Only active contracts can be terminated.");

            contract.Status = ContractStatus.Terminated;
            contract.EndDate = DateTime.UtcNow;
            contract.Notes = string.IsNullOrWhiteSpace(contract.Notes)
                ? $"Terminated: {reason}"
                : $"{contract.Notes}\n\nTerminated: {reason}";
            contract.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            return new { success = true, message = "Contract terminated successfully" };
        }

        // ═══════════════════════════════════════════════════════════════════
        //  UPLOAD DOCUMENT — PDF of signed contract
        // ═══════════════════════════════════════════════════════════════════
        public async Task<object> UploadDocumentAsync(int contractId, IFormFile document)
        {
            var contract = await _db.Contracts.FindAsync(contractId)
                ?? throw new KeyNotFoundException($"Contract {contractId} not found.");

            var dir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "contracts");
            Directory.CreateDirectory(dir);

            var ext = Path.GetExtension(document.FileName);
            var fileName = $"{contract.Reference}_{DateTime.UtcNow:yyyyMMddHHmmss}{ext}";
            var filePath = Path.Combine(dir, fileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            await document.CopyToAsync(stream);

            contract.DocumentPath = $"/uploads/contracts/{fileName}";
            contract.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return new { success = true, documentUrl = contract.DocumentPath };
        }

        // ═══════════════════════════════════════════════════════════════════
        //  AMENDMENTS
        // ═══════════════════════════════════════════════════════════════════
        public async Task<object> AddAmendmentAsync(int contractId, AmendmentCreateDTO dto)
        {
            var contract = await _db.Contracts
                .Include(c => c.Employee)
                .FirstOrDefaultAsync(c => c.Id == contractId)
                ?? throw new KeyNotFoundException($"Contract {contractId} not found.");

            if (contract.Status != ContractStatus.Active)
                throw new InvalidOperationException("Amendments can only be added to active contracts.");

            var reference = await GenerateReferenceAsync("AVN");

            var amendment = new ContractAmendment
            {
                ContractId = contractId,
                Reference = reference,
                Description = dto.Description.Trim(),
                Type = dto.Type,
                PreviousValue = dto.PreviousValue,
                NewValue = dto.NewValue,
                EffectiveDate = dto.EffectiveDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.ContractAmendments.Add(amendment);

            // If it's a salary change, update the contract and employee
            if (dto.Type == AmendmentType.SalaryChange && decimal.TryParse(dto.NewValue, out var newSalary))
            {
                contract.BaseSalary = newSalary;
                contract.Employee.BaseSalary = newSalary;

                _db.EmployeeHistories.Add(new EmployeeHistory
                {
                    EmployeeId = contract.EmployeeId,
                    ChangeType = EmployeeHistoryType.SalaryChange,
                    PreviousValue = dto.PreviousValue,
                    NewValue = dto.NewValue,
                    EffectiveDate = amendment.EffectiveDate,
                    Note = $"Amendment {reference}: {dto.Description}",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();

            return new { success = true, message = "Amendment added successfully", data = new { amendment.Id, amendment.Reference } };
        }

        public async Task<IEnumerable<AmendmentResponseDTO>> GetAmendmentsAsync(int contractId)
        {
            var amendments = await _db.ContractAmendments
                .Where(a => a.ContractId == contractId)
                .OrderByDescending(a => a.EffectiveDate)
                .ToListAsync();

            return amendments.Select(a => new AmendmentResponseDTO
            {
                Id = a.Id,
                ContractId = a.ContractId,
                Reference = a.Reference,
                Description = a.Description,
                Type = a.Type.ToString(),
                PreviousValue = a.PreviousValue,
                NewValue = a.NewValue,
                EffectiveDate = DateOnly.FromDateTime(a.EffectiveDate),
                DocumentUrl = a.DocumentPath,
                CreatedAt = a.CreatedAt
            });
        }

        public async Task<object> UploadAmendmentDocumentAsync(int contractId, int amendmentId, IFormFile document)
        {
            var amendment = await _db.ContractAmendments
                .FirstOrDefaultAsync(a => a.Id == amendmentId && a.ContractId == contractId)
                ?? throw new KeyNotFoundException($"Amendment {amendmentId} not found on contract {contractId}.");

            var dir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "amendments");
            Directory.CreateDirectory(dir);

            var ext = Path.GetExtension(document.FileName);
            var fileName = $"{amendment.Reference}_{DateTime.UtcNow:yyyyMMddHHmmss}{ext}";
            var filePath = Path.Combine(dir, fileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            await document.CopyToAsync(stream);

            amendment.DocumentPath = $"/uploads/amendments/{fileName}";
            amendment.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return new { success = true, documentUrl = amendment.DocumentPath };
        }

        // ═══════════════════════════════════════════════════════════════════
        //  EXPIRING CONTRACTS — alert for contracts ending soon
        // ═══════════════════════════════════════════════════════════════════
        public async Task<IEnumerable<ExpiringContractDTO>> GetExpiringContractsAsync(int daysBeforeExpiry = 30)
        {
            var cutoff = DateTime.UtcNow.AddDays(daysBeforeExpiry);

            var expiring = await _db.Contracts
                .Include(c => c.Employee).ThenInclude(e => e.User)
                .Where(c => c.Status == ContractStatus.Active
                         && c.EndDate != null
                         && c.EndDate <= cutoff)
                .OrderBy(c => c.EndDate)
                .ToListAsync();

            return expiring.Select(c => new ExpiringContractDTO
            {
                ContractId = c.Id,
                EmployeeId = c.EmployeeId,
                EmployeeName = $"{c.Employee.User.FirstName} {c.Employee.User.LastName}",
                Reference = c.Reference,
                ContractType = c.Type.ToString(),
                EndDate = DateOnly.FromDateTime(c.EndDate!.Value),
                DaysRemaining = (c.EndDate.Value - DateTime.UtcNow).Days
            });
        }

        // ═══════════════════════════════════════════════════════════════════
        //  PRIVATE HELPERS
        // ═══════════════════════════════════════════════════════════════════
        private async Task<string> GenerateReferenceAsync(string prefix)
        {
            var year = DateTime.UtcNow.Year;
            var count = prefix == "AVN"
                ? await _db.ContractAmendments.CountAsync()
                : await _db.Contracts.CountAsync();

            return $"{prefix}-{year}-{(count + 1):D5}";
        }

        private static ContractResponseDTO MapToDTO(Contract c) => new()
        {
            Id = c.Id,
            EmployeeId = c.EmployeeId,
            EmployeeName = $"{c.Employee.User.FirstName} {c.Employee.User.LastName}",
            Reference = c.Reference,
            Type = c.Type.ToString(),
            Status = c.Status.ToString(),
            StartDate = DateOnly.FromDateTime(c.StartDate),
            EndDate = c.EndDate.HasValue ? DateOnly.FromDateTime(c.EndDate.Value) : null,
            TrialPeriodMonths = c.TrialPeriodMonths,
            TrialEndDate = c.TrialEndDate.HasValue ? DateOnly.FromDateTime(c.TrialEndDate.Value) : null,
            BaseSalary = c.BaseSalary,
            WorkSchedule = c.WorkSchedule,
            Notes = c.Notes,
            DocumentUrl = c.DocumentPath,
            PreviousContractId = c.PreviousContractId,
            AmendmentCount = c.Amendments?.Count ?? 0,
            CreatedAt = c.CreatedAt
        };
    }
}
