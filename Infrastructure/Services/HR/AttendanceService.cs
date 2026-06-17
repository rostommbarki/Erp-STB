using ERP_Platform_API.Application.DTOs.Common;
using ERP_Platform_API.Application.DTOs.HR.Attendance;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Domain.Entities.HR;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.HR
{
    public class AttendanceService(AppDbContext db) : IAttendanceService
    {
        private readonly AppDbContext _db = db;

        // Standard shift: 08:00 – 17:00
        private static readonly TimeOnly ShiftStart = new(8, 0);
        private static readonly TimeOnly ShiftEnd = new(17, 0);

        public async Task<AttendanceRecordResponseDTO> ClockInAsync(int EmployeeId, ClockInDTO dto)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            if (dto.Date != today)
                throw new InvalidOperationException("You can only clock in for the current date");

            var existing = await _db.AttendanceRecords
                .FirstOrDefaultAsync(a => a.EmployeeId == EmployeeId && a.Date == dto.Date);

            if (existing != null)
                throw new InvalidOperationException($"Employee already has a clock-in for {dto.Date}.");

            // Use server time, ignore dto.ClockIn
            var now = TimeOnly.FromDateTime(DateTime.Now);
            var lateMinutes = now > ShiftStart ? (int)(now - ShiftStart).TotalMinutes : 0;

            var record = new AttendanceRecord
            {
                EmployeeId = EmployeeId,
                Date = dto.Date,
                ClockIn = now, // server time
                LateMinutes = lateMinutes,
                Notes = dto.Notes,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.AttendanceRecords.Add(record);
            await _db.SaveChangesAsync();

            return await MapAsync(record.Id);
        }

        public async Task<AttendanceRecordResponseDTO> ClockOutAsync(int EmployeeId, ClockOutDTO dto)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);

            if (dto.Date != today)
                throw new InvalidOperationException("You can only clock out for the current date");

            var record = await _db.AttendanceRecords
                .FirstOrDefaultAsync(a => a.EmployeeId == EmployeeId && a.Date == dto.Date)
                    ?? throw new KeyNotFoundException($"No clock-in found for employee on {dto.Date}.");

            if (record.ClockOut.HasValue)
                throw new InvalidOperationException("Employee already clocked out today.");

            // Use server time, ignore dto.ClockOut
            var now = TimeOnly.FromDateTime(DateTime.Now);
            record.ClockOut = now;

            // Calculate overtime (if applicable)
            if (now > ShiftEnd)
                record.OvertimeMinutes = (int)(now - ShiftEnd).TotalMinutes;

            await _db.SaveChangesAsync();

            return await MapAsync(record.Id);
        }

        public async Task<AttendanceRecordResponseDTO?> GetTodayRecordAsync(int employeeId)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);

            var record = await _db.AttendanceRecords
                .Include(a => a.Employee)
                .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date == today);

            return record == null ? null : await MapAsync(record.Id);
        }

        public async Task<MonthlyAttendanceReportDTO> GetMonthlyReportAsync(int employeeId, int year, int month)
        {
            var employee = await _db.Employees
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.Id == employeeId)
                    ?? throw new KeyNotFoundException($"Employee not found.");

            var records = await _db.AttendanceRecords
                .Include(a => a.Employee)
                    .ThenInclude(e => e.User)
                .Where(a => a.EmployeeId == employeeId 
                    && a.Date.Year == year 
                    && a.Date.Month == month)
                .OrderBy(a => a.Date)
                .ToListAsync();

            var workingDays = GetWorkingDaysInMonth(year, month);
            var daysPresent = records.Count;

            return new MonthlyAttendanceReportDTO
            {
                EmployeeId = employeeId,
                EmployeeName = $"{employee.User.FirstName} {employee.User.LastName}",
                Month = month,
                Year = year,
                WorkingDaysInMonth = workingDays,
                DaysPresent = daysPresent,
                DaysAbsent = workingDays - daysPresent,
                TotalLateMinutes = records.Sum(r => r.LateMinutes),
                TotalOvertimeMinutes = records.Sum(r => r.OvertimeMinutes),
                // DailyRecords = records.Select(MapRecordToDTO).ToList()
            };
        }

        public async Task<DepartmentAttendanceReportDTO> GetDepartmentReportAsync(int departmentId, int year, int month)
        {
            var department = await _db.Departments.FindAsync(departmentId)
                ?? throw new KeyNotFoundException($"Department not found.");

            var employees = await _db.Employees
                .Where(e => e.DepartmentId == departmentId)
                .ToListAsync();

            var reports = new List<MonthlyAttendanceReportDTO>();
            foreach (var emp in employees)
                reports.Add(await GetMonthlyReportAsync(emp.Id, year, month));

            return new DepartmentAttendanceReportDTO
            {
                DepartmentId = departmentId,
                DepartmentName = department.Name,
                Month = month,
                Year = year,
                EmployeeReports = reports
            };
        }

        public async Task<AgencyAttendanceReportDTO> GetAgencyReportAsync(int agencyId, int year, int month)
        {
            var agency = await _db.Agencies.FindAsync(agencyId)
                ?? throw new KeyNotFoundException($"Agency not found.");

            var employees = await _db.Employees
                .Where(e => e.AgencyId == agencyId)
                .ToListAsync();

            var reports = new List<MonthlyAttendanceReportDTO>();
            foreach (var emp in employees)
                reports.Add(await GetMonthlyReportAsync(emp.Id, year, month));

            return new AgencyAttendanceReportDTO
            {
                AgencyId = agencyId,
                AgencyName = agency.Name,
                Month = month,
                Year = year,
                EmployeeReports = reports
            };
        }

        public async Task<PagedResult<AttendanceRecordResponseDTO>> GetEmployeeAttendanceAsync(
            int employeeId,
            DateOnly? from,
            DateOnly? to,
            int pageNumber,
            int pageSize)
        {
            // Base query
            var query = _db.AttendanceRecords
                .Include(a => a.Employee)
                    .ThenInclude(e => e.User)
                .Where(a => a.EmployeeId == employeeId);

            // Apply date filters only if provided
            if (from.HasValue)
                query = query.Where(a => a.Date >= from.Value);

            if (to.HasValue)
                query = query.Where(a => a.Date <= to.Value);

            // Total count (before pagination)
            var totalCount = await query.CountAsync();

            // Pagination + ordering
            var records = await query
                .OrderBy(a => a.Date)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var items = records.Select(MapRecordToDTO).ToList();

            // success response
            return new PagedResult<AttendanceRecordResponseDTO>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize,
            };
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────

        private async Task<AttendanceRecordResponseDTO> MapAsync(int id)
        {
            var record = await _db.AttendanceRecords
                .Include(r => r.Employee)
                    .ThenInclude(e => e.User)
                .Include(r => r.Employee)
                    .ThenInclude(e => e.Department)
                .FirstOrDefaultAsync(r => r.Id == id);

            return MapRecordToDTO(record!);
        }

        private static AttendanceRecordResponseDTO MapRecordToDTO(AttendanceRecord r) => new()
        {
            Id = r.Id,
            EmployeeId = r.EmployeeId,
            EmployeeName = r.Employee != null ? $"{r.Employee.User.FirstName} {r.Employee.User.LastName}" : string.Empty,
            Date = r.Date,
            ClockIn = r.ClockIn,
            ClockOut = r.ClockOut,
            LateMinutes = r.LateMinutes,
            OvertimeMinutes = r.OvertimeMinutes,
            Notes = r.Notes
        };

        private static int GetWorkingDaysInMonth(int year, int month)
        {
            var daysInMonth = DateTime.DaysInMonth(year, month);
            int count = 0;
            for (int d = 1; d <= daysInMonth; d++)
            {
                var day = new DateTime(year, month, d).DayOfWeek;
                if (day != DayOfWeek.Saturday && day != DayOfWeek.Sunday)
                    count++;
            }
            return count;
        }
    }
}
