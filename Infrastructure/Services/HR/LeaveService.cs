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

            _db.LeaveTypes.Add(lt);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Leave type cretaed successfully",
                data = new
                {
                    lt.Id, 
                    lt.Name,
                }
            };
        }

        //  Requests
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

        public async Task<LeaveRequestResponseDTO> ApproveByManagerAsync(int requestId, int managerId, LeaveRequestActionDTO dto)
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

            return await MapRequestToResponseAsync(requestId);
        }

        public async Task<LeaveRequestResponseDTO> ApproveByHRAsync(int requestId, int hrId, LeaveRequestActionDTO dto)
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

            return await MapRequestToResponseAsync(requestId);
        }

        public async Task<LeaveRequestResponseDTO> RejectLeaveAsync(int requestId, int actorId, LeaveRequestActionDTO dto)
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
            return await MapRequestToResponseAsync(requestId);
        }

        public async Task<LeaveRequestResponseDTO> CancelLeaveAsync(int requestId, int employeeId)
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
            return await MapRequestToResponseAsync(requestId);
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
