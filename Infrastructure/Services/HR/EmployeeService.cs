using ERP_Platform_API.Application.DTOs.HR.Employee;
using ERP_Platform_API.Application.Enums;
using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Application.Interfaces;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Domain.Entities;
using ERP_Platform_API.Domain.Entities.HR;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.HR
{
    public class EmployeeService(
        AppDbContext db,
        IHttpContextAccessor httpContextAccessor,
        IEmailService emailService) : IEmployeeService
    {
        private readonly AppDbContext _db = db;
        private readonly IHttpContextAccessor _http = httpContextAccessor;
        private readonly IEmailService _emailService = emailService;

        // ── CREATE ────────────────────────────────────────────────────────────
        public async Task<EmployeeResponseDTO> CreateEmployeeAsync(EmployeeCreateDTO dto)
        {
            User? user = null;
            string? rawPassword = null;

            if (dto.UserId.HasValue)
            {
                // Link to existing user — verify they exist and don't already have an employee record
                user = await _db.Users.FindAsync(dto.UserId.Value)
                    ?? throw new KeyNotFoundException("User not found.");

                var alreadyEmployee = await _db.Employees
                    .AnyAsync(e => e.UserId == dto.UserId.Value);

                if (alreadyEmployee)
                    throw new InvalidOperationException(
                        "This user already has an employee record.");
            }
            else
            {
                // One-step creation: create User then Employee
                if (string.IsNullOrWhiteSpace(dto.Email))
                    throw new ArgumentException(
                        "Email is required when creating a new employee account.");

                // Check email not already taken
                var emailTaken = await _db.Users
                    .AnyAsync(u => u.Email.ToLower() == dto.Email.ToLower());

                if (emailTaken)
                    throw new InvalidOperationException(
                        $"A user with email '{dto.Email}' already exists. " +
                        "Use UserId to link an existing user to an employee record.");

                rawPassword = string.IsNullOrWhiteSpace(dto.Password)
                    ? GenerateRandomPassword()
                    : dto.Password;

                user = new User
                {
                    FirstName = dto.FirstName,
                    LastName = dto.LastName,
                    Email = dto.Email.ToLower().Trim(),
                    Password = BCrypt.Net.BCrypt.HashPassword(rawPassword),
                    RoleId = dto.RoleId ?? (int)UserRole.Employee,
                    IsApproved = true,
                    // HR-created accounts are pre-verified — no email flow needed
                    EmailVerifiedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _db.Users.Add(user);

                // Flush to get User.Id before creating Employee
                await _db.SaveChangesAsync();
            }

            // Validate referenced entities
            if (dto.RoleId.HasValue && !await _db.Roles.AnyAsync(r => r.Id == dto.RoleId.Value))
                throw new KeyNotFoundException(
                    $"Role {dto.RoleId.Value} does not exist.");

            if (!await _db.Departments.AnyAsync(d => d.Id == dto.DepartmentId))
                throw new KeyNotFoundException(
                    $"Department {dto.DepartmentId} does not exist.");

            if (dto.AgencyId.HasValue && !await _db.Agencies.AnyAsync(a => a.Id == dto.AgencyId.Value))
                throw new KeyNotFoundException(
                    $"Agency {dto.AgencyId.Value} does not exist.");

            if (dto.ManagerId.HasValue && !await _db.Employees.AnyAsync(e => e.Id == dto.ManagerId.Value))
                throw new KeyNotFoundException(
                    $"Manager (Employee) {dto.ManagerId.Value} does not exist.");

            // Check CIN uniqueness
            var cinExists = await _db.Employees.AnyAsync(e => e.CIN == dto.CIN);
            if (cinExists)
                throw new InvalidOperationException(
                    $"CIN '{dto.CIN}' is already registered.");

            // Build Employee record — all HR data lives here, never on User
            var employee = new Employee
            {
                UserId = user.Id,
                CIN = dto.CIN,
                DateOfBirth = dto.DateOfBirth,
                Gender = dto.Gender,
                Phone = dto.Phone,
                Address = dto.Address,
                IsHeadOfFamily = dto.IsHeadOfFamily,
                HireDate = DateTime.SpecifyKind(
                    dto.HireDate.ToDateTime(TimeOnly.MinValue),
                    DateTimeKind.Utc),
                ContractType = dto.ContractType,
                ContractEndDate = dto.ContractEndDate.HasValue
                    ? DateTime.SpecifyKind(
                        dto.ContractEndDate.Value.ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc)
                    : null,
                BaseSalary = dto.BaseSalary,
                Category = dto.Category,
                PositionTitle = dto.PositionTitle,
                DepartmentId = dto.DepartmentId,
                AgencyId = dto.AgencyId,
                ManagerId = dto.ManagerId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.Employees.Add(employee);
            await _db.SaveChangesAsync();

            // Update User role if specified
            if (dto.RoleId.HasValue && user.RoleId != dto.RoleId.Value)
            {
                user.RoleId = dto.RoleId.Value;
                await _db.SaveChangesAsync();
            }

            // Send welcome email with credentials for newly created users
            if (rawPassword != null)
                await _emailService.SendNewAccountEmailAsync(
                    user.Email, user.FirstName, rawPassword);

            return await MapToResponseAsync(employee.Id);
        }

        // ── UPDATE ────────────────────────────────────────────────────────────
        public async Task<EmployeeResponseDTO> UpdateEmployeeAsync(int employeeId, EmployeeUpdateDTO dto)
        {
            var employee = await _db.Employees
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.Id == employeeId)
                    ?? throw new KeyNotFoundException($"Employee {employeeId} not found.");

            // Track significant changes in history before applying them
            if (dto.BaseSalary.HasValue && dto.BaseSalary != employee.BaseSalary)
                await AddHistoryAsync(employeeId, new EmployeeHistoryCreateDTO
                {
                    ChangeType = EmployeeHistoryType.SalaryChange,
                    PreviousValue = employee.BaseSalary?.ToString("F3"),
                    NewValue = dto.BaseSalary.Value.ToString("F3"),
                    EffectiveDate = DateTime.UtcNow,
                    Note = "Salary updated"
                });

            if (dto.DepartmentId.HasValue && dto.DepartmentId != employee.DepartmentId)
                await AddHistoryAsync(employeeId, new EmployeeHistoryCreateDTO
                {
                    ChangeType = EmployeeHistoryType.DepartmentChange,
                    PreviousValue = employee.DepartmentId?.ToString(),
                    NewValue = dto.DepartmentId.Value.ToString(),
                    EffectiveDate = DateTime.UtcNow,
                    Note = "Department transfer"
                });

            if (dto.PositionTitle != null && dto.PositionTitle != employee.PositionTitle)
                await AddHistoryAsync(employeeId, new EmployeeHistoryCreateDTO
                {
                    ChangeType = EmployeeHistoryType.Promotion,
                    PreviousValue = employee.PositionTitle,
                    NewValue = dto.PositionTitle,
                    EffectiveDate = DateTime.UtcNow,
                    Note = "Position change"
                });

            if (dto.AgencyId.HasValue && dto.AgencyId != employee.AgencyId)
                await AddHistoryAsync(employeeId, new EmployeeHistoryCreateDTO
                {
                    ChangeType = EmployeeHistoryType.AgencyChange,
                    PreviousValue = employee.AgencyId?.ToString(),
                    NewValue = dto.AgencyId.Value.ToString(),
                    EffectiveDate = DateTime.UtcNow,
                    Note = "Agency mutation"
                });

            // Validate and apply changes
            if (dto.DepartmentId.HasValue)
            {
                if (!await _db.Departments.AnyAsync(d => d.Id == dto.DepartmentId.Value))
                    throw new KeyNotFoundException(
                        $"Department {dto.DepartmentId.Value} does not exist.");
                employee.DepartmentId = dto.DepartmentId.Value;
            }

            if (dto.AgencyId.HasValue)
            {
                if (!await _db.Agencies.AnyAsync(a => a.Id == dto.AgencyId.Value))
                    throw new KeyNotFoundException(
                        $"Agency {dto.AgencyId.Value} does not exist.");
                employee.AgencyId = dto.AgencyId.Value;
            }

            if (dto.ManagerId.HasValue)
            {
                // Prevent self-assignment as manager
                if (dto.ManagerId.Value == employeeId)
                    throw new InvalidOperationException(
                        "An employee cannot be their own manager.");

                if (!await _db.Employees.AnyAsync(e => e.Id == dto.ManagerId.Value))
                    throw new KeyNotFoundException(
                        $"Manager (Employee) {dto.ManagerId.Value} does not exist.");

                employee.ManagerId = dto.ManagerId.Value;
            }

            // Role update lives on User, not Employee
            if (dto.RoleId.HasValue)
            {
                if (!await _db.Roles.AnyAsync(r => r.Id == dto.RoleId.Value))
                    throw new KeyNotFoundException(
                        $"Role {dto.RoleId.Value} does not exist.");
                employee.User.RoleId = dto.RoleId.Value;
            }

            // Apply remaining Employee fields
            if (dto.Phone != null) employee.Phone = dto.Phone;
            if (dto.Address != null) employee.Address = dto.Address;
            if (dto.ContractType.HasValue) employee.ContractType = dto.ContractType.Value;
            if (dto.ContractEndDate.HasValue)
                employee.ContractEndDate = DateTime.SpecifyKind(
                    dto.ContractEndDate.Value.ToDateTime(TimeOnly.MinValue),
                    DateTimeKind.Utc);
            if (dto.BaseSalary.HasValue) employee.BaseSalary = dto.BaseSalary.Value;
            if (dto.Category != null) employee.Category = dto.Category;
            if (dto.PositionTitle != null) employee.PositionTitle = dto.PositionTitle;
            employee.IsHeadOfFamily = dto.IsHeadOfFamily;

            await _db.SaveChangesAsync();

            return await MapToResponseAsync(employeeId);
        }

        // ── GET BY ID ─────────────────────────────────────────────────────────
        public async Task<EmployeeResponseDTO> GetByIdAsync(int employeeId) =>
            await MapToResponseAsync(employeeId);

        // ── GET ALL ───────────────────────────────────────────────────────────
        public async Task<IEnumerable<EmployeeResponseDTO>> GetAllAsync(
            int? departmentId = null,
            int? agencyId = null)
        {
            var query = _db.Employees
                .Include(e => e.User)
                .Include(e => e.Department)
                .Include(e => e.Agency)
                .Include(e => e.Manager)
                    .ThenInclude(m => m!.User)
                .AsQueryable();

            if (departmentId.HasValue)
                query = query.Where(e => e.DepartmentId == departmentId.Value);

            if (agencyId.HasValue)
                query = query.Where(e => e.AgencyId == agencyId.Value);

            var employees = await query
                .OrderBy(e => e.User.LastName)
                .ThenBy(e => e.User.FirstName)
                .ToListAsync();

            return employees.Select(MapToResponseDTO);
        }

        // ── SOFT DELETE ───────────────────────────────────────────────────────
        public async Task DeleteAsync(int employeeId)
        {
            var employee = await _db.Employees
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.Id == employeeId)
                    ?? throw new KeyNotFoundException($"Employee {employeeId} not found.");

            // Deactivate auth account — they can no longer log in
            employee.User.IsApproved = false;

            await _db.SaveChangesAsync();
        }

        // ── UPLOAD PHOTO ──────────────────────────────────────────────────────
        public async Task<string> UploadPhotoAsync(int employeeId, IFormFile photo)
        {
            var employee = await _db.Employees.FindAsync(employeeId)
                ?? throw new KeyNotFoundException("Employee not found.");

            var uploadsDir = Path.Combine(
                Directory.GetCurrentDirectory(), "wwwroot", "uploads", "photos");

            Directory.CreateDirectory(uploadsDir);

            var ext = Path.GetExtension(photo.FileName);
            var fileName = $"emp_{employeeId}_{DateTime.UtcNow:yyyyMMddHHmmss}{ext}";
            var filePath = Path.Combine(uploadsDir, fileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            await photo.CopyToAsync(stream);

            employee.PhotoPath = $"/uploads/photos/{fileName}";
            await _db.SaveChangesAsync();

            return employee.PhotoPath;
        }

        // ── ORG CHART ─────────────────────────────────────────────────────────
        public async Task<OrgChartNodeDTO> GetOrgChartAsync()
        {
            var employees = await _db.Employees
                .Include(e => e.User)
                .Include(e => e.Department)
                .ToListAsync();

            OrgChartNodeDTO BuildNode(Employee emp)
            {
                var subordinates = employees
                    .Where(e => e.ManagerId == emp.Id)
                    .ToList();

                return new OrgChartNodeDTO
                {
                    Id = emp.Id,
                    FullName = $"{emp.User.FirstName} {emp.User.LastName}",
                    PositionTitle = emp.PositionTitle ?? string.Empty,
                    DepartmentName = emp.Department?.Name ?? string.Empty,
                    PhotoUrl = emp.PhotoPath,
                    ManagerId = emp.ManagerId,
                    Subordinates = subordinates.Select(BuildNode).ToList()
                };
            }

            var roots = employees.Where(e => e.ManagerId == null).ToList();

            if (roots.Count == 1)
                return BuildNode(roots[0]);

            return new OrgChartNodeDTO
            {
                Id = 0,
                FullName = "Organisation",
                PositionTitle = "Root",
                DepartmentName = string.Empty,
                Subordinates = roots.Select(BuildNode).ToList()
            };
        }

        // ── HISTORY ───────────────────────────────────────────────────────────
        public async Task<IEnumerable<EmployeeHistoryResponseDTO>> GetHistoryAsync(int employeeId)
        {
            var history = await _db.EmployeeHistories
                .Where(h => h.EmployeeId == employeeId)   // ← EmployeeId not UserId
                .OrderByDescending(h => h.EffectiveDate)
                .ToListAsync();

            return history.Select(h => new EmployeeHistoryResponseDTO
            {
                Id = h.Id,
                ChangeType = h.ChangeType.ToString(),
                PreviousValue = h.PreviousValue,
                NewValue = h.NewValue,
                EffectiveDate = h.EffectiveDate,
                Note = h.Note,
                CreatedAt = h.CreatedAt
            });
        }

        public async Task AddHistoryAsync(int employeeId, EmployeeHistoryCreateDTO dto)
        {
            var history = new EmployeeHistory
            {
                EmployeeId = employeeId, // ← EmployeeId not UserId
                ChangeType = dto.ChangeType,
                PreviousValue = dto.PreviousValue,
                NewValue = dto.NewValue,
                EffectiveDate = DateTime.SpecifyKind(dto.EffectiveDate, DateTimeKind.Utc),
                Note = dto.Note,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.EmployeeHistories.Add(history);
            await _db.SaveChangesAsync();
        }

        // ── PRIVATE HELPERS ───────────────────────────────────────────────────
        private async Task<EmployeeResponseDTO> MapToResponseAsync(int employeeId)
        {
            var employee = await _db.Employees
                .Include(e => e.User)
                .Include(e => e.Department)
                .Include(e => e.Agency)
                .Include(e => e.Manager)
                    .ThenInclude(m => m!.User)       // load manager's User for their name
                .FirstOrDefaultAsync(e => e.Id == employeeId)
                    ?? throw new KeyNotFoundException($"Employee {employeeId} not found.");

            return MapToResponseDTO(employee);
        }

        private static EmployeeResponseDTO MapToResponseDTO(Employee e) => new()
        {
            Id = e.Id,
            UserId = e.UserId,
            FullName = $"{e.User.FirstName} {e.User.LastName}",
            FirstName = e.User.FirstName,
            LastName = e.User.LastName,
            CIN = e.CIN ?? string.Empty,
            DateOfBirth = e.DateOfBirth ?? default,
            Gender = e.Gender.ToString() ?? string.Empty,
            Phone = e.Phone,
            Address = e.Address,
            PhotoUrl = e.PhotoPath,
            HireDate = e.HireDate.HasValue
                ? DateOnly.FromDateTime(e.HireDate.Value)
                : default,
            ContractType = e.ContractType?.ToString() ?? string.Empty,
            ContractEndDate = e.ContractEndDate.HasValue
                ? DateOnly.FromDateTime(e.ContractEndDate.Value)
                : null,
            BaseSalary = e.BaseSalary ?? 0m,
            Category = e.Category,
            PositionTitle = e.PositionTitle ?? string.Empty,
            DepartmentId = e.DepartmentId ?? 0,
            DepartmentName = e.Department?.Name ?? string.Empty,
            AgencyId = e.AgencyId,
            AgencyName = e.Agency?.Name,
            ManagerId = e.ManagerId,
            // Manager name comes from Manager.User — two hops
            ManagerName = e.Manager != null
                ? $"{e.Manager.User.FirstName} {e.Manager.User.LastName}"
                : null,
            CreatedAt = e.CreatedAt
        };

        private static string GenerateRandomPassword(int length = 12)
        {
            const string chars =
                "ABCDEFGHJKLMNOPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz0123456789!@#$%^&*";

            return new string(Enumerable.Repeat(chars, length)
                .Select(s => s[System.Security.Cryptography.RandomNumberGenerator
                    .GetInt32(s.Length)])
                .ToArray());
        }
    }
}