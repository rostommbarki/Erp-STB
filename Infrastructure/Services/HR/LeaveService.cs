using ERP_Platform_API.Application.DTOs.HR.Leave;
using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Domain.Entities.HR;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.HR
{
    public class LeaveService(AppDbContext db) : ILeaveService
    {
        private readonly AppDbContext _db = db;

        // ─── Tunisian public holidays (hardcoded, update annually) ───────────────
        private static readonly HashSet<DateOnly> TunisianPublicHolidays =
        [
            new DateOnly(2025, 1, 1), // Jour de l'An
            new DateOnly(2025, 3, 20), // Fête de l'Indépendance
            new DateOnly(2025, 4, 9), // Journée des Martyrs
            new DateOnly(2025, 5, 1), // Fête du Travail
            new DateOnly(2025, 6, 1), // Aïd El Fitr (approx)
            new DateOnly(2025, 6, 2), // Aïd El Fitr
            new DateOnly(2025, 6, 9), // Fête de la République
            new DateOnly(2025, 7, 7), // Aïd El Idha (approx)
            new DateOnly(2025, 7, 8), // Aïd El Idha
            new DateOnly(2025, 7, 25), // Fête de la République
            new DateOnly(2025, 8, 13), // Fête de la Femme
            new DateOnly(2025, 10, 15), // Aïd El Hijja (approx)
            new DateOnly(2025, 10, 23), // Journée de l'Évacuation
            new DateOnly(2025, 11, 7), // Journée Nationale
            new DateOnly(2025, 12, 17), // Révolution
        ];

        // ─── Leave Types ─────────────────────────────────────────────────────────
        public async Task<IEnumerable<LeaveTypeResponseDTO>> GetLeaveTypesAsync()
        {
            var types = await _db.LeaveTypes.ToListAsync();
            return types.Select(t => new LeaveTypeResponseDTO
            {
                Id = t.Id,
                Name = t.Name,
                AnnualAllowanceDays = t.AnnualAllowanceDays,
                IsCarryForward = t.IsCarryForward,
                RequiresJustification = t.RequiresJustification
            });
        }

        public async Task<object> GetLeaveTypeByIdAsync(int typeId)
        {
            var leaveType = await _db.LeaveTypes
                .FirstOrDefaultAsync(lt => lt.Id == typeId)
                ?? throw new KeyNotFoundException($"Leave type not found.");

            // success response
            return new
            {
                data = leaveType
            };
        }
 
        public async Task<object> CreateLeaveTypeAsync(LeaveTypeCreateDTO dto)
        {
            var lt = new LeaveType
            {
                Name = dto.Name,
                AnnualAllowanceDays = dto.AnnualAllowanceDays,
                IsCarryForward = dto.IsCarryForward,
                RequiresJustification = dto.RequiresJustification,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            // Validate name uniqueness if being changed
            if (await _db.LeaveTypes.AnyAsync(lt => lt.Name == dto.Name))
            {
                throw new InvalidOperationException(
                    $"A leave type named '{dto.Name}' already exists.");
            }

            _db.LeaveTypes.Add(lt);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Leave type created successfully",
                data = new
                {
                    lt.Id, 
                    lt.Name,
                }
            };
        }

        public async Task<object> UpdateLeaveTypeAsync(int id, LeaveTypeUpdateDTO dto)
        {
            var leaveType = await _db.LeaveTypes
                .FirstOrDefaultAsync(lt => lt.Id == id)
                    ?? throw new KeyNotFoundException($"Leave type not found.");

            // Validate name uniqueness if being changed
            if (dto.Name != null
                && dto.Name != leaveType.Name
                && await _db.LeaveTypes.AnyAsync(lt => lt.Name == dto.Name && lt.Id != id))
            {
                throw new InvalidOperationException(
                    $"A leave type named '{dto.Name}' already exists.");
            }

            // Validate day count if being changed
            if (dto.AnnualAllowanceDays.HasValue && dto.AnnualAllowanceDays.Value <= 0)
                throw new ArgumentException(
                    "Annual allowance days must be greater than zero.");

            // Apply changes — only update fields that were provided
            if (dto.Name != null) leaveType.Name = dto.Name.Trim();
            if (dto.AnnualAllowanceDays.HasValue) leaveType.AnnualAllowanceDays = dto.AnnualAllowanceDays.Value;
            if (dto.IsCarryForward.HasValue) leaveType.IsCarryForward = dto.IsCarryForward.Value;
            if (dto.RequiresJustification.HasValue) leaveType.RequiresJustification = dto.RequiresJustification.Value;

            leaveType.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Leave type updated successfully",
                data = new
                {
                    leaveType.Id,
                    leaveType.Name,
                    leaveType.AnnualAllowanceDays,
                    leaveType.IsCarryForward,
                    leaveType.RequiresJustification,
                }
            };
        }

        public async Task<object> DeleteLeaveTypeAsync(int id)
        {
            var leaveType = await _db.LeaveTypes
                .FirstOrDefaultAsync(lt => lt.Id == id)
                    ?? throw new KeyNotFoundException($"Leave type {id} not found.");

            // Guard: prevent deleting a type that has active or pending leave requests
            // Deleting would orphan historical records and break balance calculations
            var hasActiveRequests = await _db.LeaveRequests.AnyAsync(r =>
                r.LeaveTypeId == id &&
                r.Status != LeaveStatus.Cancelled &&
                r.Status != LeaveStatus.Rejected);

            if (hasActiveRequests)
                throw new InvalidOperationException(
                    "Cannot delete this leave type because it has active or pending leave requests. " +
                    "Cancel or reject all associated requests first.");

            // Guard: prevent deleting a type that has employee leave balances
            var hasBalances = await _db.LeaveBalances.AnyAsync(b => b.LeaveTypeId == id);

            if (hasBalances)
                throw new InvalidOperationException(
                    "Cannot delete this leave type because employees have leave balances assigned to it. " +
                    "Remove all associated balances first.");

            _db.LeaveTypes.Remove(leaveType);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Leave type deleted successfully"
            };
        }

        /* _________________
        
            REQUESTS
         _________________ */
        public async Task<object> SubmitLeaveRequestAsync(int employeeId, LeaveRequestCreateDTO dto, IFormFile? justification)
        {
            var leaveType = await _db.LeaveTypes.FindAsync(dto.LeaveTypeId)
                ?? throw new KeyNotFoundException("Leave type not found.");

            var totalDays = CalculateWorkingDays(dto.StartDate, dto.EndDate);
            if (totalDays <= 0)
                throw new InvalidOperationException("Leave period must include at least one working day.");

            // Check balance
            var balance = await GetOrCreateBalanceAsync(employeeId, dto.LeaveTypeId, dto.StartDate.Year);
            if (balance.RemainingDays < totalDays)
                throw new InvalidOperationException($"Insufficient leave balance. Available: {balance.RemainingDays} days, requested: {totalDays} days.");

            string? justificationPath = null;
            if (justification != null)
            {
                var dir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "justifications");
                Directory.CreateDirectory(dir);
                var fileName = $"justif_{employeeId}_{DateTime.UtcNow:yyyyMMddHHmmss}{Path.GetExtension(justification.FileName)}";
                var filePath = Path.Combine(dir, fileName);
                using var stream = new FileStream(filePath, FileMode.Create);
                await justification.CopyToAsync(stream);
                justificationPath = $"/uploads/justifications/{fileName}";
            }

            var request = new LeaveRequest
            {
                EmployeeId = employeeId,
                LeaveTypeId = dto.LeaveTypeId,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                TotalDays = totalDays,
                Reason = dto.Reason,
                JustificationFilePath = justificationPath,
                Status = LeaveStatus.Pending,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            
            _db.LeaveRequests.Add(request);

            // Reserve pending days
            balance.PendingDays += totalDays;
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Leave request submitted successfully",
                data = new
                {
                    request.Id
                }
            };
        }

        public async Task<LeaveRequestResponseDTO> GetLeaveRequestByIdAsync(int id) => await MapRequestToResponseAsync(id);

        public async Task<IEnumerable<LeaveRequestResponseDTO>> GetAllLeaveRequestsAsync(int? employeeId = null, string? status = null)
        {
            var query = _db.LeaveRequests
                .Include(r => r.Employee)
                    .ThenInclude(e => e.User)
                .Include(r => r.LeaveType)
                .AsQueryable();

            if (employeeId.HasValue) query = query.Where(r => r.EmployeeId == employeeId);

            if (!string.IsNullOrEmpty(status) && Enum.TryParse<LeaveStatus>(status, true, out var s))
                query = query.Where(r => r.Status == s);

            var requests = await query
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync();

            return requests.Select(MapRequestToDTO);
        }

        
        public async Task<object> UpdateLeaveRequestAsync(
            int requestId,
            int employeeId,
            UpdateLeaveRequestDTO dto,
            IFormFile? newJustification)
        {
            var request = await _db.LeaveRequests
                .FindAsync(requestId)
                ?? throw new KeyNotFoundException("Leave request not found.");

            // Authorization: only the owner can update
            if (request.EmployeeId != employeeId)
                throw new UnauthorizedAccessException("You can only update your own requests.");

            // Status check: only pending requests can be modified
            if (request.Status != LeaveStatus.Pending)
                throw new InvalidOperationException("Only pending requests can be updated.");

            // If leave type is changed, verify it exists
            LeaveType? leaveType = null;
            if (dto.LeaveTypeId.HasValue && dto.LeaveTypeId != request.LeaveTypeId)
            {
                leaveType = await _db.LeaveTypes.FindAsync(dto.LeaveTypeId.Value)
                    ?? throw new KeyNotFoundException("Leave type not found.");
            }

            // Capture old values for balance adjustment
            var oldLeaveTypeId = request.LeaveTypeId;
            var oldTotalDays = request.TotalDays;
            var year = request.StartDate.Year; // year of the original request – adjust if start date changed

            // Apply simple fields
            if (!string.IsNullOrWhiteSpace(dto.Reason))
                request.Reason = dto.Reason;

            bool datesOrTypeChanged = false;

            if (dto.StartDate.HasValue || dto.EndDate.HasValue || dto.LeaveTypeId.HasValue)
            {
                var newStart = dto.StartDate ?? request.StartDate;
                var newEnd = dto.EndDate ?? request.EndDate;

                if (newStart > newEnd)
                    throw new InvalidOperationException("Start date must be before or equal to end date.");

                var newTotalDays = CalculateWorkingDays(newStart, newEnd);
                if (newTotalDays <= 0)
                    throw new InvalidOperationException("Leave period must include at least one working day.");

                var newLeaveTypeId = dto.LeaveTypeId ?? request.LeaveTypeId;

                // Check balance for the new configuration
                // (use the year of the new start date for balance lookup)
                var balance = await GetOrCreateBalanceAsync(employeeId, newLeaveTypeId, newStart.Year);

                // Temporarily remove old pending days to avoid double counting
                // (if the balance year changed, the old pending days might be in a different year record)
                // We'll release old pending days from the original balance record first.
                var oldBalance = await GetOrCreateBalanceAsync(employeeId, oldLeaveTypeId, year);
                oldBalance.PendingDays -= oldTotalDays;

                // Now check if new balance has enough remaining days
                if (balance.RemainingDays + oldTotalDays < newTotalDays)
                {
                    // Actually, we've already released old pending from old balance.
                    // The new balance's RemainingDays is total days - used days - pending days (including possibly other requests). So we need to check if new balance.RemainingDays >= newTotalDays.
                    if (balance.RemainingDays < newTotalDays)
                        throw new InvalidOperationException($"Insufficient leave balance. Available: {balance.RemainingDays} days, requested: {newTotalDays} days.");
                }

                // apply changes
                request.StartDate = newStart;
                request.EndDate = newEnd;
                request.TotalDays = newTotalDays;
                request.LeaveTypeId = newLeaveTypeId;

                // Reserve the new pending days on the new balance
                balance.PendingDays += newTotalDays;

                datesOrTypeChanged = true;
            }

            // Handle justification file
            if (newJustification != null)
            {
                // A new file is uploaded → delete old one and save the new one
                if (!string.IsNullOrEmpty(request.JustificationFilePath))
                {
                    var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", request.JustificationFilePath.TrimStart('/'));
                    if (File.Exists(oldPath))
                        File.Delete(oldPath);
                }

                var dir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "justifications");
                Directory.CreateDirectory(dir);

                var fileName = $"justif_{employeeId}_{DateTime.UtcNow:yyyyMMddHHmmss}{Path.GetExtension(newJustification.FileName)}";
                var filePath = Path.Combine(dir, fileName);

                using var stream = new FileStream(filePath, FileMode.Create);
                await newJustification.CopyToAsync(stream);

                request.JustificationFilePath = $"/uploads/justifications/{fileName}";
            }
            else if (dto.RemoveJustification)
            {
                // User explicitly requested to remove the existing file
                if (!string.IsNullOrEmpty(request.JustificationFilePath))
                {
                    var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", request.JustificationFilePath.TrimStart('/'));
                    if (File.Exists(oldPath))
                        File.Delete(oldPath);
                }

                request.JustificationFilePath = null;
            }

            request.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Leave request updated successfully",
                data = new { 
                    request.Id 
                }
            };
        }


        public async Task<IEnumerable<LeaveRequestResponseDTO>> GetAuthenticatedUserRequestsAsync(int employeeId)
        {
            var query = _db.LeaveRequests
                .Where(lt => lt.EmployeeId == employeeId)
                .Include(r => r.Employee)
                    .ThenInclude(e => e.User)
                .Include(r => r.LeaveType)
                .AsQueryable();

            var requests = await query
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync();

            return requests.Select(MapRequestToDTO);
        }

        public async Task<object> ApproveByManagerAsync(int requestId, int managerId, LeaveRequestActionDTO dto)
        {
            var request = await _db.LeaveRequests.FindAsync(requestId)
                ?? throw new KeyNotFoundException("Leave request not found.");

            if (request.Status != LeaveStatus.Pending)
                throw new InvalidOperationException("Only pending requests can be approved by manager.");

            request.Status = LeaveStatus.ApprovedByManager;
            request.ManagerId = managerId;
            request.ManagerNote = dto.Note;
            request.ManagerActionAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // success response
            return new {
                sucess = true,
                message = "Leave request approved successfully",
                data = new
                {
                    request.Id
                }
            };
        }

        public async Task<object> ApproveByHRAsync(int requestId, int hrId, LeaveRequestActionDTO dto)
        {
            var request = await _db.LeaveRequests.FindAsync(requestId)
                ?? throw new KeyNotFoundException("Leave request not found.");

            if (request.Status != LeaveStatus.ApprovedByManager)
                throw new InvalidOperationException("Request must be approved by manager first.");

            request.Status = LeaveStatus.ApprovedByHR;
            request.HRId = hrId;
            request.HRNote = dto.Note;
            request.HRActionAt = DateTime.UtcNow;

            // Move from pending to used
            var balance = await GetOrCreateBalanceAsync(request.EmployeeId, request.LeaveTypeId, request.StartDate.Year);
            balance.PendingDays -= request.TotalDays;
            balance.UsedDays += request.TotalDays;

            await _db.SaveChangesAsync();

            // success response
            return new {
                sucess = true,
                message = "Leave request approved by HR successfully",
                data = new
                {
                    request.Id
                }
            };
        }

        public async Task<object> RejectLeaveAsync(int requestId, int actorId, LeaveRequestActionDTO dto)
        {
            var request = await _db.LeaveRequests.FindAsync(requestId)
                ?? throw new KeyNotFoundException("Leave request not found.");

            if (request.Status == LeaveStatus.ApprovedByHR || request.Status == LeaveStatus.Cancelled)
                throw new InvalidOperationException("Cannot reject this request.");

            // Release pending days
            if (request.Status == LeaveStatus.Pending || request.Status == LeaveStatus.ApprovedByManager)
            {
                var balance = await GetOrCreateBalanceAsync(request.EmployeeId, request.LeaveTypeId, request.StartDate.Year);
                balance.PendingDays -= request.TotalDays;
            }

            request.Status = LeaveStatus.Rejected;
            request.HRNote ??= dto.Note;

            await _db.SaveChangesAsync();

            // success response
            return new {
                sucess = true,
                message = "Leave request is rejected",
                data = new
                {
                    request.Id
                }
            };
        }

        public async Task<object> CancelLeaveAsync(int requestId, int employeeId)
        {
            var request = await _db.LeaveRequests.FindAsync(requestId)
                ?? throw new KeyNotFoundException("Leave request not found.");

            if (request.EmployeeId != employeeId)
                throw new UnauthorizedAccessException("You can only cancel your own requests.");

            if (request.Status == LeaveStatus.ApprovedByHR)
                throw new InvalidOperationException("Cannot cancel an HR-approved request.");

            if (request.Status == LeaveStatus.Pending || request.Status == LeaveStatus.ApprovedByManager)
            {
                var balance = await GetOrCreateBalanceAsync(request.EmployeeId, request.LeaveTypeId, request.StartDate.Year);
                balance.PendingDays -= request.TotalDays;
            }

            request.Status = LeaveStatus.Cancelled;

            await _db.SaveChangesAsync();

            // success response
            return new {
                sucess = true,
                message = "Leave request is cancelled",
                data = new
                {
                    request.Id
                }
            };
        }



        // ─── Balances ────────────────────────────────────────────────────────────
        public async Task<IEnumerable<LeaveBalanceSummaryDTO>> GetLeaveBalancesAsync(int employeeId, int? year = null)
        {
            var targetYear = year ?? DateTime.UtcNow.Year;
            var balances = await _db.LeaveBalances
                .Include(b => b.LeaveType)
                .Where(b => b.EmployeeId == employeeId && b.Year == targetYear)
                .ToListAsync();

            // Auto-initialize if empty (ensures user always sees defaults)
            if (balances.Count == 0)
            {
                await InitializeLeaveBalancesAsync(employeeId, targetYear);
                balances = await _db.LeaveBalances
                    .Include(b => b.LeaveType)
                    .Where(b => b.EmployeeId == employeeId && b.Year == targetYear)
                    .ToListAsync();
            }

            return balances.Select(b => new LeaveBalanceSummaryDTO
            {
                LeaveTypeId = b.LeaveTypeId,
                LeaveTypeName = b.LeaveType.Name,
                Year = b.Year,
                AllocatedDays = b.AllocatedDays,
                UsedDays = b.UsedDays,
                PendingDays = b.PendingDays,
                RemainingDays = b.RemainingDays
            });
        }

        public async Task InitializeLeaveBalancesAsync(int employeeId, int year)
        {
            var leaveTypes = await _db.LeaveTypes.ToListAsync();
            foreach (var lt in leaveTypes)
            {
                var exists = await _db.LeaveBalances.AnyAsync(b =>
                    b.EmployeeId == employeeId && b.LeaveTypeId == lt.Id && b.Year == year);

                if (!exists)
                {
                    _db.LeaveBalances.Add(new LeaveBalance
                    {
                        EmployeeId = employeeId,
                        LeaveTypeId = lt.Id,
                        Year = year,
                        AllocatedDays = lt.AnnualAllowanceDays,
                        UsedDays = 0,
                        PendingDays = 0,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }
            }
            await _db.SaveChangesAsync();
        }

        // ─── Team Calendar ───────────────────────────────────────────────────────

        public async Task<IEnumerable<TeamCalendarEntryDTO>> GetTeamCalendarAsync(int departmentId, int? month = null, int? year = null)
        {
            var targetYear = year ?? DateTime.UtcNow.Year;

            var query = _db.LeaveRequests
                .Include(r => r.Employee)
                .Include(r => r.LeaveType)
                .Where(r => r.Employee.DepartmentId == departmentId
                         && r.StartDate.Year == targetYear
                         && (r.Status == LeaveStatus.ApprovedByManager || r.Status == LeaveStatus.ApprovedByHR));

            if (month.HasValue)
                query = query.Where(r => r.StartDate.Month == month || r.EndDate.Month == month);

            var requests = await query.ToListAsync();
            return requests.Select(r => new TeamCalendarEntryDTO
            {
                EmployeeId = r.EmployeeId,
                EmployeeName = $"{r.Employee.User.FirstName} {r.Employee.User.LastName}",
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                LeaveTypeName = r.LeaveType.Name,
                Status = r.Status.ToString()
            });
        }

        // ─── Private helpers ─────────────────────────────────────────────────────

        private static decimal CalculateWorkingDays(DateOnly start, DateOnly end)
        {
            if (end < start) return 0;
            decimal count = 0;
            var current = start;
            while (current <= end)
            {
                if (current.DayOfWeek != DayOfWeek.Saturday &&
                    current.DayOfWeek != DayOfWeek.Sunday &&
                    !TunisianPublicHolidays.Contains(current))
                    count++;
                current = current.AddDays(1);
            }
            return count;
        }

        private async Task<LeaveBalance> GetOrCreateBalanceAsync(int employeeId, int leaveTypeId, int year)
        {
            var balance = await _db.LeaveBalances
                .FirstOrDefaultAsync(b => b.EmployeeId == employeeId 
                        && b.LeaveTypeId == leaveTypeId 
                        && b.Year == year);

            if (balance == null)
            {
                var lt = await _db.LeaveTypes.FindAsync(leaveTypeId)!;
                balance = new LeaveBalance
                {
                    EmployeeId = employeeId,
                    LeaveTypeId = leaveTypeId,
                    Year = year,
                    AllocatedDays = lt?.AnnualAllowanceDays ?? 0,
                    UsedDays = 0,
                    PendingDays = 0,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _db.LeaveBalances.Add(balance);
                await _db.SaveChangesAsync();
            }
            return balance;
        }

        private async Task<LeaveRequestResponseDTO> MapRequestToResponseAsync(int id)
        {
            var r = await _db.LeaveRequests
                .Include(x => x.Employee)
                    .ThenInclude(e => e.User)
                .Include(x => x.LeaveType)
                .FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new KeyNotFoundException("Leave request not found.");

            return MapRequestToDTO(r);
        }

        private static LeaveRequestResponseDTO MapRequestToDTO(LeaveRequest r) => new()
        {
            Id = r.Id,
            EmployeeId = r.EmployeeId,
            EmployeeName = r.Employee.User.FirstName + " " + r.Employee.User.LastName,
            EmployeePhoto = r.Employee.PhotoPath,
            EmployeePosition = r.Employee.PositionTitle!,
            LeaveTypeId = r.LeaveTypeId,
            LeaveTypeName = r.LeaveType?.Name ?? string.Empty,
            StartDate = r.StartDate,
            EndDate = r.EndDate,
            TotalDays = r.TotalDays,
            Reason = r.Reason,
            JustificationFileUrl = r.JustificationFilePath,
            Status = r.Status.ToString(),
            ManagerNote = r.ManagerNote,
            HRNote = r.HRNote,
            ManagerActionAt = r.ManagerActionAt,
            HRActionAt = r.HRActionAt,
            CreatedAt = r.CreatedAt
        };
    }
}
