using ERP_Platform_API.Application.DTOs.Common;
using ERP_Platform_API.Application.DTOs.HR.Employee;
using ERP_Platform_API.Application.Enums;
using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Application.Interfaces;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Domain.Entities;
using ERP_Platform_API.Domain.Entities.HR;
using ERP_Platform_API.Infrastructure.Data;
using ERP_Platform_API.Infrastructure.Helpers;
using ERP_Platform_API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.HR
{
    public class EmployeeService(
        AppDbContext db,
        IHttpContextAccessor httpContextAccessor,
        IEmailService emailService,
        IJwtService jwtService, 
        IConfiguration config) : IEmployeeService
    {
        private readonly AppDbContext _db = db;
        private readonly IHttpContextAccessor _http = httpContextAccessor;
        private readonly IEmailService _emailService = emailService;
        private readonly AuthHelpers _authHelpers = new(db, jwtService, config, httpContextAccessor);

        // Create an Eployee record
        public async Task<object> CreateEmployeeAsync(EmployeeCreateDTO dto)
        {
            // Validate everything BEFORE touching the database
            var emailTaken = await _db.Users
                .AnyAsync(u => u.Email.ToLower() == dto.Email.ToLower().Trim());

            if (emailTaken)
                throw new InvalidOperationException(
                    $"Email '{dto.Email}' is already registered.");

            var cinExists = await _db.Employees.AnyAsync(e => e.CIN == dto.CIN);
            if (cinExists)
                throw new InvalidOperationException(
                    $"CIN '{dto.CIN}' is already registered.");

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

            if (dto.ContractType == ContractType.CDD && dto.ContractEndDate == null)
                throw new ArgumentException(
                    "Contract end date is required for CDD contracts.");

            if(dto.ContractEndDate.HasValue && dto.ContractEndDate <= DateOnly.FromDateTime(DateTime.UtcNow))
                throw new ArgumentException(
                    "Contract end date cannot be in the past");

            if (dto.DateOfBirth >= DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-18))
                throw new ArgumentException(
                    "Employee must be at least 18 years old.");

            if (dto.HireDate > DateOnly.FromDateTime(DateTime.UtcNow))
                throw new ArgumentException(
                    "Hire date cannot be in the future.");

            // All validations passed — open transaction
            // Both User and Employee are created atomically.
            // If anything fails after the first SaveChangesAsync,
            // the entire transaction rolls back — no orphaned records.
            // Generating Verification Token to store it in DB
            var (rawToken, hashedToken, expiresAt) = await _authHelpers.GenerateVerificationToken();

            await using var transaction = await _db.Database.BeginTransactionAsync();

            try
            {
                // Create User
                var rawPassword = string.IsNullOrWhiteSpace(dto.Password)
                    ? GenerateRandomPassword()
                    : dto.Password;

                var user = new User
                {
                    FirstName = dto.FirstName.Trim(),
                    LastName = dto.LastName.Trim(),
                    Email = dto.Email.ToLower().Trim(),
                    Password = BCrypt.Net.BCrypt.HashPassword(rawPassword),
                    RoleId = dto.RoleId ?? (int)UserRole.Employee,
                    IsApproved = dto.IsApproved,
                    EmailVerifiedAt = null,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _db.Users.Add(user);
                await _db.SaveChangesAsync(); // user.Id is now populated

                // Create Employee linked to the new User
                var employee = new Employee
                {
                    UserId = user.Id,

                    // Personal
                    CIN = dto.CIN.Trim(),
                    DateOfBirth = dto.DateOfBirth,
                    PlaceOfBirth = dto.PlaceOfBirth?.Trim(),
                    Gender = dto.Gender,
                    Nationality = dto.Nationality?.Trim(),
                    MaritalStatus = dto.MaritalStatus,
                    Phone = dto.Phone?.Trim(),
                    SecondPhone = dto.SecondPhone?.Trim(),
                    PersonalEmail = dto.PersonalEmail?.Trim().ToLower(),
                    Address = dto.Address?.Trim(),
                    City = dto.City?.Trim(),
                    PostalCode = dto.PostalCode?.Trim(),
                    IsHeadOfFamily = dto.IsHeadOfFamily,
                    BloodType = dto.BloodType?.Trim(),

                    // Emergency Contact
                    EmergencyContactName = dto.EmergencyContactName?.Trim(),
                    EmergencyContactPhone = dto.EmergencyContactPhone?.Trim(),
                    EmergencyContactRelation = dto.EmergencyContactRelation?.Trim(),

                    // Banking
                    BankName = dto.BankName?.Trim(),
                    RIB = dto.RIB?.Trim(),

                    // Professional
                    RegistrationNumber = dto.RegistrationNumber?.Trim(),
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
                    Category = dto.Category?.Trim(),
                    PositionTitle = dto.PositionTitle.Trim(),
                    Grade = dto.Grade?.Trim(),
                    Echelon = dto.Echelon,
                    EmploymentStatus = EmploymentStatus.Active,

                    // Qualifications
                    QualificationLevel = dto.QualificationLevel,
                    Diploma = dto.Diploma?.Trim(),
                    Specialization = dto.Specialization?.Trim(),
                    YearsOfExperience = dto.YearsOfExperience,
                    PreviousEmployer = dto.PreviousEmployer?.Trim(),

                    // Assignment
                    DepartmentId = dto.DepartmentId,
                    AgencyId = dto.AgencyId,
                    ManagerId = dto.ManagerId,

                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _db.Employees.Add(employee);
                await _db.SaveChangesAsync(); // employee.Id is now populated

                // Create Email Verification Token Object
                var emailVerificationToken = new EmailVerification
                {
                    UserId = user.Id,
                    Email = dto.Email.ToLower().Trim(),
                    Token = hashedToken,
                    ExpiresAt = expiresAt,
                    IsUsed = false,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                };

                // Save Token to DB
                _db.EmailVerifications.Add(emailVerificationToken);

                // Seed leave balances
                await SeedLeaveBalancesAsync(employee.Id);

                // Commit — both records are now permanently saved
                await transaction.CommitAsync();

                // Send welcome email outside transaction
                // Email is fire-and-forget — a slow or failing SMTP server
                // must never roll back a successfully created employee
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await _emailService.SendNewAccountEmailAsync(user.Email, user.FirstName, rawPassword);
                        await _emailService.SendVerificationEmailAsync(user.Email, user.FirstName, rawToken);
                    }
                    catch (Exception ex)
                    {
                        Console.Error.WriteLine($"Failed to send welcome email to {user.Email}: {ex.Message}");
                    }
                });

                // success response
                return new
                {
                    success = true,
                    message = "Employee created successfully"
                };
            }
            catch
            {
                await transaction.RollbackAsync();
                throw; // re-throw so GlobalExceptionHandler maps it to the correct HTTP status
            }
        }


        // ── UPDATE ────────────────────────────────────────────────────────────
        public async Task<object> UpdateEmployeeAsync(int employeeId, EmployeeUpdateDTO dto)
        {
            var employee = await _db.Employees
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.Id == employeeId)
                    ?? throw new KeyNotFoundException($"Employee {employeeId} not found.");

            // Validate referenced entities
            if (dto.DepartmentId.HasValue &&
                !await _db.Departments.AnyAsync(d => d.Id == dto.DepartmentId.Value))
                throw new KeyNotFoundException($"Department {dto.DepartmentId.Value} not found.");

            if (dto.AgencyId.HasValue &&
                !await _db.Agencies.AnyAsync(a => a.Id == dto.AgencyId.Value))
                throw new KeyNotFoundException($"Agency {dto.AgencyId.Value} not found.");

            if (dto.ManagerId.HasValue)
            {
                if (dto.ManagerId.Value == employeeId)
                    throw new InvalidOperationException(
                        "An employee cannot be their own manager.");

                if (!await _db.Employees.AnyAsync(e => e.Id == dto.ManagerId.Value))
                    throw new KeyNotFoundException(
                        $"Manager (Employee) {dto.ManagerId.Value} not found.");

                if (await IsCircularManagerAsync(dto.ManagerId.Value, employeeId))
                    throw new InvalidOperationException(
                        "Circular management chain detected.");
            }

            if (dto.RoleId.HasValue &&
                !await _db.Roles.AnyAsync(r => r.Id == dto.RoleId.Value))
                throw new KeyNotFoundException($"Role {dto.RoleId.Value} not found.");

            // Contract end date guard
            var effectiveContractType = dto.ContractType ?? employee.ContractType;
            var effectiveContractEndDate = dto.ContractEndDate ??
                (employee.ContractEndDate.HasValue
                    ? DateOnly.FromDateTime(employee.ContractEndDate.Value)
                    : null);

            if (effectiveContractType == ContractType.CDD && effectiveContractEndDate == null)
                throw new ArgumentException("Contract end date is required for CDD contracts.");

            // Transaction

            await using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                // History tracking
                var historyEntries = new List<EmployeeHistory>();

                if (dto.BaseSalary.HasValue && dto.BaseSalary != employee.BaseSalary)
                    historyEntries.Add(new EmployeeHistory
                    {
                        EmployeeId = employeeId,
                        ChangeType = EmployeeHistoryType.SalaryChange,
                        PreviousValue = employee.BaseSalary?.ToString("F3"),
                        NewValue = dto.BaseSalary.Value.ToString("F3"),
                        EffectiveDate = DateTime.UtcNow,
                        Note = "Salary updated",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });

                if (dto.DepartmentId.HasValue && dto.DepartmentId != employee.DepartmentId)
                    historyEntries.Add(new EmployeeHistory
                    {
                        EmployeeId = employeeId,
                        ChangeType = EmployeeHistoryType.DepartmentChange,
                        PreviousValue = employee.DepartmentId?.ToString(),
                        NewValue = dto.DepartmentId.Value.ToString(),
                        EffectiveDate = DateTime.UtcNow,
                        Note = "Department transfer",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });

                if (dto.PositionTitle != null && dto.PositionTitle != employee.PositionTitle)
                    historyEntries.Add(new EmployeeHistory
                    {
                        EmployeeId = employeeId,
                        ChangeType = EmployeeHistoryType.Promotion,
                        PreviousValue = employee.PositionTitle,
                        NewValue = dto.PositionTitle,
                        EffectiveDate = DateTime.UtcNow,
                        Note = "Position change",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });

                if (dto.AgencyId.HasValue && dto.AgencyId != employee.AgencyId)
                    historyEntries.Add(new EmployeeHistory
                    {
                        EmployeeId = employeeId,
                        ChangeType = EmployeeHistoryType.AgencyChange,
                        PreviousValue = employee.AgencyId?.ToString(),
                        NewValue = dto.AgencyId.Value.ToString(),
                        EffectiveDate = DateTime.UtcNow,
                        Note = "Agency mutation",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });

                // Apply changes
                // User fields — only update when provided
                if (dto.FirstName != null) employee.User.FirstName = dto.FirstName.Trim();
                if (dto.LastName != null) employee.User.LastName  = dto.LastName.Trim();
                if (dto.Email != null) employee.User.Email = dto.Email.ToLower().Trim();
                if (dto.RoleId.HasValue) employee.User.RoleId = dto.RoleId.Value;

                // ── Personal ─────────────────────────────────────────────
                if (dto.Cin != null) employee.CIN = dto.Cin.Trim();
                if (dto.DateOfBirth.HasValue) employee.DateOfBirth = dto.DateOfBirth.Value;
                if (dto.PlaceOfBirth != null) employee.PlaceOfBirth = dto.PlaceOfBirth.Trim();
                if (dto.Gender.HasValue) employee.Gender = dto.Gender.Value;
                if (dto.Nationality != null) employee.Nationality = dto.Nationality.Trim();
                if (dto.MaritalStatus.HasValue) employee.MaritalStatus = dto.MaritalStatus.Value;
                if (dto.Phone != null) employee.Phone = dto.Phone.Trim();
                if (dto.SecondPhone != null) employee.SecondPhone = dto.SecondPhone.Trim();
                if (dto.PersonalEmail != null) employee.PersonalEmail = dto.PersonalEmail.Trim().ToLower();
                if (dto.Address != null) employee.Address = dto.Address.Trim();
                if (dto.City != null) employee.City = dto.City.Trim();
                if (dto.PostalCode != null) employee.PostalCode = dto.PostalCode.Trim();
                if (dto.IsHeadOfFamily.HasValue) employee.IsHeadOfFamily = dto.IsHeadOfFamily.Value;
                if (dto.BloodType != null) employee.BloodType = dto.BloodType.Trim();

                // ── Emergency Contact ────────────────────────────────────
                if (dto.EmergencyContactName != null) employee.EmergencyContactName = dto.EmergencyContactName.Trim();
                if (dto.EmergencyContactPhone != null) employee.EmergencyContactPhone = dto.EmergencyContactPhone.Trim();
                if (dto.EmergencyContactRelation != null) employee.EmergencyContactRelation = dto.EmergencyContactRelation.Trim();

                // ── Banking ──────────────────────────────────────────────
                if (dto.BankName != null) employee.BankName = dto.BankName.Trim();
                if (dto.RIB != null) employee.RIB = dto.RIB.Trim();

                // ── Professional ─────────────────────────────────────────
                if (dto.RegistrationNumber != null) employee.RegistrationNumber = dto.RegistrationNumber.Trim();
                if (dto.HireDate.HasValue) employee.HireDate = DateTime.SpecifyKind(
                            dto.HireDate.Value, DateTimeKind.Utc);
                if (dto.ContractType.HasValue) employee.ContractType = dto.ContractType.Value;
                if (dto.ContractEndDate.HasValue) employee.ContractEndDate = DateTime.SpecifyKind(
                    dto.ContractEndDate.Value.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
                if (dto.BaseSalary.HasValue) employee.BaseSalary = dto.BaseSalary.Value;
                if (!string.IsNullOrWhiteSpace(dto.Category)) employee.Category = dto.Category.Trim();
                if (!string.IsNullOrWhiteSpace(dto.PositionTitle)) employee.PositionTitle = dto.PositionTitle.Trim();
                if (dto.Grade != null) employee.Grade = dto.Grade.Trim();
                if (dto.Echelon.HasValue) employee.Echelon = dto.Echelon.Value;
                if (dto.EmploymentStatus.HasValue) employee.EmploymentStatus = dto.EmploymentStatus.Value;

                // ── Qualifications ───────────────────────────────────────
                if (dto.QualificationLevel.HasValue) employee.QualificationLevel = dto.QualificationLevel.Value;
                if (dto.Diploma != null) employee.Diploma = dto.Diploma.Trim();
                if (dto.Specialization != null) employee.Specialization = dto.Specialization.Trim();
                if (dto.YearsOfExperience.HasValue) employee.YearsOfExperience = dto.YearsOfExperience.Value;
                if (dto.PreviousEmployer != null) employee.PreviousEmployer = dto.PreviousEmployer.Trim();

                // ── FK fields — ALWAYS assign, null = unassign ──────────
                employee.DepartmentId = dto.DepartmentId;
                employee.AgencyId = dto.AgencyId;
                employee.ManagerId = dto.ManagerId;

                if (historyEntries.Count > 0)
                    _db.EmployeeHistories.AddRange(historyEntries);

                await _db.SaveChangesAsync();
                await transaction.CommitAsync();

                // success response
                return new
                {
                    success = true,
                    message = "Employee updated successfully",
                    data = new { 
                        Id = employeeId 
                    }
                };
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }


        // ── GET BY ID ─────────────────────────────────────────────────────────
        public async Task<EmployeeResponseDTO> GetByIdAsync(int employeeId) =>
            await MapToResponseAsync(employeeId);


        // ── GET ALL ───────────────────────────────────────────────────────────
        public async Task<PagedResult<EmployeeResponseDTO>> GetAllAsync(EmployeeQueryParams query)
        {
            var queryable = _db.Employees
                .Include(e => e.User)
                .Include(e => e.Department)
                .Include(e => e.Agency)
                .Include(e => e.Manager)
                    .ThenInclude(m => m!.User)
                .AsQueryable();

            // Search — name, CIN, position, category, matricule
            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var term = query.Search.Trim().ToLower();
                queryable = queryable.Where(e =>
                    e.User.FirstName.ToLower().Contains(term) ||
                    e.User.LastName.ToLower().Contains(term)  ||
                    (e.User.FirstName + " " + e.User.LastName).ToLower().Contains(term) ||
                    (e.CIN != null && e.CIN.ToLower().Contains(term))           ||
                    (e.PositionTitle != null && e.PositionTitle.ToLower().Contains(term)) ||
                    (e.Category != null && e.Category.ToLower().Contains(term)) ||
                    (e.RegistrationNumber != null && e.RegistrationNumber.ToLower().Contains(term))
                );
            }

            // Exact filters
            if (query.DepartmentId.HasValue)
                queryable = queryable.Where(e => e.DepartmentId == query.DepartmentId.Value);

            if (query.AgencyId.HasValue)
                queryable = queryable.Where(e => e.AgencyId == query.AgencyId.Value);

            if (query.ManagerId.HasValue)
                queryable = queryable.Where(e => e.ManagerId == query.ManagerId.Value);

            if (query.Gender.HasValue)
                queryable = queryable.Where(e => e.Gender == query.Gender.Value);

            if (query.ContractType.HasValue)
                queryable = queryable.Where(e => e.ContractType == query.ContractType.Value);

            if (query.EmploymentStatus.HasValue)
                queryable = queryable.Where(e => e.EmploymentStatus == query.EmploymentStatus.Value);

            // Sorting
            queryable = query.OrderBy?.ToLower() switch
            {
                "firstname" => query.Desc
                    ? queryable.OrderByDescending(e => e.User.FirstName)
                    : queryable.OrderBy(e => e.User.FirstName),

                "hiredate" => query.Desc
                    ? queryable.OrderByDescending(e => e.HireDate)
                    : queryable.OrderBy(e => e.HireDate),

                "salary" => query.Desc
                    ? queryable.OrderByDescending(e => e.BaseSalary)
                    : queryable.OrderBy(e => e.BaseSalary),

                "department" => query.Desc
                    ? queryable.OrderByDescending(e => e.Department!.Name)
                    : queryable.OrderBy(e => e.Department!.Name),

                "agency" => query.Desc
                    ? queryable.OrderByDescending(e => e.Agency!.Name)
                    : queryable.OrderBy(e => e.Agency!.Name),

                // Default — last name then first name
                _ => query.Desc
                    ? queryable.OrderByDescending(e => e.User.LastName)
                        .ThenByDescending(e => e.User.FirstName)
                    : queryable.OrderBy(e => e.User.LastName)
                        .ThenBy(e => e.User.FirstName),
            };

            // Pagination
            var totalCount = await queryable.CountAsync();

            // Materialize first — MapToDTO accesses nested User which can't be
            // translated to SQL as a static method call
            var entities = await queryable
                .Skip((query.PageNumber - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync();

            var items = entities.Select(MapToResponseDTO).ToList();

            return new PagedResult<EmployeeResponseDTO>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize,
            };
        }


        // Get all Employees (No pagination or filtering) -- used for select dropdowns
        public async Task<object> GetEmployeesListAsync()
        {
            return await _db.Employees
                .Include(e => e.User)
                .OrderBy(e => e.User.LastName)
                .ThenBy(e => e.User.FirstName)
                .Select(e => new {
                    e.Id,
                    FullName = e.User.FirstName + " " + e.User.LastName,
                    e.PhotoPath
                })
                .ToListAsync();
        }

        // ── DELETE ───────────────────────────────────────────────────────
        public async Task<object> DeleteAsync(int employeeId)
        {
            var employee = await _db.Employees
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.Id == employeeId)
                    ?? throw new KeyNotFoundException($"Employee {employeeId} not found.");

            // Deactivate auth account — they can no longer log in
            employee.User.IsApproved = false;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Employee deleted successfully"
            };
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
                    .ThenInclude(m => m!.User) // load manager's User for their name
                .FirstOrDefaultAsync(e => e.Id == employeeId)
                    ?? throw new KeyNotFoundException($"Employee {employeeId} not found.");

            return MapToResponseDTO(employee);
        }

        private static EmployeeResponseDTO MapToResponseDTO(Employee e) => new()
        {
            Id = e.Id,
            UserId = e.UserId,

            // Account
            FullName = $"{e.User.FirstName} {e.User.LastName}",
            FirstName = e.User.FirstName,
            LastName = e.User.LastName,
            Email = e.User.Email,

            // Personal
            CIN = e.CIN ?? string.Empty,
            DateOfBirth = e.DateOfBirth ?? default,
            PlaceOfBirth = e.PlaceOfBirth,
            Gender = e.Gender.ToString() ?? string.Empty,
            Nationality = e.Nationality,
            MaritalStatus = e.MaritalStatus?.ToString(),
            Phone = e.Phone,
            SecondPhone = e.SecondPhone,
            PersonalEmail = e.PersonalEmail,
            Address = e.Address,
            City = e.City,
            PostalCode = e.PostalCode,
            PhotoUrl = e.PhotoPath,
            IsHeadOfFamily = e.IsHeadOfFamily,
            BloodType = e.BloodType,

            // Emergency Contact
            EmergencyContactName = e.EmergencyContactName,
            EmergencyContactPhone = e.EmergencyContactPhone,
            EmergencyContactRelation = e.EmergencyContactRelation,

            // Banking
            BankName = e.BankName,
            RIB = e.RIB,

            // Professional
            RegistrationNumber = e.RegistrationNumber,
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
            Grade = e.Grade,
            Echelon = e.Echelon,
            EmploymentStatus = e.EmploymentStatus.ToString(),

            // Qualifications
            QualificationLevel = e.QualificationLevel?.ToString(),
            Diploma = e.Diploma,
            Specialization = e.Specialization,
            YearsOfExperience = e.YearsOfExperience,
            PreviousEmployer = e.PreviousEmployer,

            // Assignment
            DepartmentId = e.DepartmentId ?? 0,
            DepartmentName = e.Department?.Name ?? string.Empty,
            AgencyId = e.AgencyId,
            AgencyName = e.Agency?.Name,
            ManagerId = e.ManagerId,
            ManagerName = e.Manager != null
                ? $"{e.Manager.User.FirstName} {e.Manager.User.LastName}"
                : null,

            // Meta
            IsApproved = e.User.IsApproved,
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

        private async Task SeedLeaveBalancesAsync(int employeeId)
        {
            var currentYear = DateTime.UtcNow.Year;
            var leaveTypes = await _db.LeaveTypes.ToListAsync();

            var balances = leaveTypes.Select(lt => new LeaveBalance
            {
                EmployeeId = employeeId,
                LeaveTypeId = lt.Id,
                Year = currentYear,
                AllocatedDays = lt.AnnualAllowanceDays,
                UsedDays = 0,
                PendingDays = 0,
                CreatedAt = lt.CreatedAt,
                UpdatedAt = DateTime.UtcNow
            }).ToList();

            _db.LeaveBalances.AddRange(balances);
            await _db.SaveChangesAsync();
        }

        // Walks up the manager chain from candidateManagerId to detect
        // if targetEmployeeId appears — prevents circular hierarchies
        private async Task<bool> IsCircularManagerAsync(int candidateManagerId, int targetEmployeeId)
        {
            var current = candidateManagerId;

            while (true)
            {
                var manager = await _db.Employees
                    .AsNoTracking()
                    .Where(e => e.Id == current)
                    .Select(e => new { e.Id, e.ManagerId })
                    .FirstOrDefaultAsync();

                if (manager == null) return false;
                if (manager.Id == targetEmployeeId) return true;
                if (manager.ManagerId == null) return false;

                current = manager.ManagerId.Value;
            }
        }
    }
}