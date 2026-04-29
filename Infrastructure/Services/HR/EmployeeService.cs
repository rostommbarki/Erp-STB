using ERP_Platform_API.Application.Enums;
using ERP_Platform_API.Application.DTOs.HR.Employee;
using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Application.Interfaces;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Domain.Entities;
using ERP_Platform_API.Domain.Entities.HR;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Linq;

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

        public async Task<EmployeeResponseDTO> CreateEmployeeAsync(EmployeeCreateDTO dto)
        {
            User? user = null;

            if (dto.UserId.HasValue)
            {
                user = await _db.Users.FindAsync(dto.UserId.Value)
                    ?? throw new KeyNotFoundException($"Employee not found.");
            }
            else
            {
                // One-step creation: Require Email
                if (string.IsNullOrWhiteSpace(dto.Email))
                    throw new ArgumentException("Email is required when creating a new employee account.");

                // Automatically generate password if not provided
                if (string.IsNullOrWhiteSpace(dto.Password))
                {
                    dto.Password = GenerateRandomPassword();
                }

                var rawPassword = dto.Password; // Keep raw for email

                // Check for existing email — if exists, we fetch and update it
                user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == dto.Email.ToLower());

                if (user == null)
                {
                    user = new User
                    {
                        FirstName = dto.FirstName,
                        LastName = dto.LastName,
                        Email = dto.Email,
                        Password = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                        RoleId = dto.RoleId ?? (int)UserRole.Employee,
                        IsApproved = true,
                        EmailVerifiedAt = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    _db.Users.Add(user);
                }
                else 
                {
                    // If user exists, force reset password to ensure admin-provided credentials work
                    user.Password = BCrypt.Net.BCrypt.HashPassword(dto.Password);
                    if (dto.RoleId.HasValue) user.RoleId = dto.RoleId.Value;
                }
            }

            // Verify existence of related entities
            if (dto.RoleId.HasValue && !await _db.Roles.AnyAsync(r => r.Id == dto.RoleId.Value))
                throw new KeyNotFoundException($"Role with ID {dto.RoleId.Value} does not exist.");

            if (!await _db.Departments.AnyAsync(d => d.Id == dto.DepartmentId))
                throw new KeyNotFoundException($"Department with ID {dto.DepartmentId} does not exist.");

            if (dto.AgencyId.HasValue && !await _db.Agencies.AnyAsync(a => a.Id == dto.AgencyId))
                throw new KeyNotFoundException($"Agency with ID {dto.AgencyId} does not exist.");

            if (dto.ManagerId.HasValue && !await _db.Users.AnyAsync(u => u.Id == dto.ManagerId))
                throw new KeyNotFoundException($"Manager with ID {dto.ManagerId} does not exist.");

            // Update user with HR info
            user.FirstName = dto.FirstName;
            user.LastName = dto.LastName;
            user.CIN = dto.CIN;
            user.DateOfBirth = dto.DateOfBirth;
            user.Gender = dto.Gender.ToString();
            user.Phone = dto.Phone;
            user.Address = dto.Address;
            user.IsHeadOfFamily = dto.IsHeadOfFamily;
            user.HireDate = DateTime.SpecifyKind(dto.HireDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            user.ContractType = dto.ContractType;
            user.ContractEndDate = dto.ContractEndDate.HasValue 
                ? DateTime.SpecifyKind(dto.ContractEndDate.Value.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc) 
                : null;
            user.BaseSalary = dto.BaseSalary;
            user.Category = dto.Category;
            user.PositionTitle = dto.PositionTitle;
            user.DepartmentId = dto.DepartmentId;
            user.AgencyId = dto.AgencyId;
            user.ManagerId = dto.ManagerId;
            if (dto.RoleId.HasValue) user.RoleId = dto.RoleId.Value;
            user.IsApproved = true; 
            user.EmailVerifiedAt ??= DateTime.UtcNow;
            user.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // Send welcome email with credentials
            if (!dto.UserId.HasValue)
            {
                await _emailService.SendNewAccountEmailAsync(user.Email, user.FirstName, dto.Password!);
            }

            return await MapToResponseAsync(user.Id);
        }

        private static string GenerateRandomPassword(int length = 12)
        {
            const string chars = "ABCDEFGHJKLMNOPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz0123456789!@#$%^&*";
            return new string(Enumerable.Repeat(chars, length)
                .Select(s => s[System.Security.Cryptography.RandomNumberGenerator.GetInt32(s.Length)]).ToArray());
        }

        public async Task<EmployeeResponseDTO> UpdateEmployeeAsync(int id, EmployeeUpdateDTO dto)
        {
            var user = await _db.Users.FindAsync(id)
                ?? throw new KeyNotFoundException($"Employee/User {id} not found.");

            // Record history for significant changes
            if (dto.BaseSalary.HasValue && dto.BaseSalary != user.BaseSalary)
                await AddHistoryAsync(id, new EmployeeHistoryCreateDTO
                {
                    ChangeType = EmployeeHistoryType.SalaryChange,
                    PreviousValue = user.BaseSalary?.ToString("F3"),
                    NewValue = dto.BaseSalary.Value.ToString("F3"),
                    EffectiveDate = DateTime.UtcNow,
                    Note = "Salary updated"
                });

            if (dto.DepartmentId.HasValue && dto.DepartmentId != user.DepartmentId)
                await AddHistoryAsync(id, new EmployeeHistoryCreateDTO
                {
                    ChangeType = EmployeeHistoryType.DepartmentChange,
                    PreviousValue = user.DepartmentId?.ToString(),
                    NewValue = dto.DepartmentId.Value.ToString(),
                    EffectiveDate = DateTime.UtcNow,
                    Note = "Department transfer"
                });

            if (dto.PositionTitle != null && dto.PositionTitle != user.PositionTitle)
                await AddHistoryAsync(id, new EmployeeHistoryCreateDTO
                {
                    ChangeType = EmployeeHistoryType.Promotion,
                    PreviousValue = user.PositionTitle,
                    NewValue = dto.PositionTitle,
                    EffectiveDate = DateTime.UtcNow,
                    Note = "Position change"
                });

            if (dto.AgencyId.HasValue && dto.AgencyId != user.AgencyId)
                await AddHistoryAsync(id, new EmployeeHistoryCreateDTO
                {
                    ChangeType = EmployeeHistoryType.AgencyChange,
                    PreviousValue = user.AgencyId?.ToString(),
                    NewValue = dto.AgencyId.Value.ToString(),
                    EffectiveDate = DateTime.UtcNow,
                    Note = "Agency mutation"
                });

            if (dto.DepartmentId.HasValue)
            {
                if (!await _db.Departments.AnyAsync(d => d.Id == dto.DepartmentId.Value))
                    throw new KeyNotFoundException($"Department with ID {dto.DepartmentId.Value} does not exist.");
                user.DepartmentId = dto.DepartmentId.Value;
            }

            if (dto.AgencyId.HasValue)
            {
                if (!await _db.Agencies.AnyAsync(a => a.Id == dto.AgencyId.Value))
                    throw new KeyNotFoundException($"Agency with ID {dto.AgencyId.Value} does not exist.");
                user.AgencyId = dto.AgencyId;
            }

            if (dto.ManagerId.HasValue)
            {
                if (!await _db.Users.AnyAsync(u => u.Id == dto.ManagerId.Value))
                    throw new KeyNotFoundException($"Manager with ID {dto.ManagerId.Value} does not exist.");
                user.ManagerId = dto.ManagerId;
            }

            if (dto.RoleId.HasValue)
            {
                if (!await _db.Roles.AnyAsync(r => r.Id == dto.RoleId.Value))
                    throw new KeyNotFoundException($"Role with ID {dto.RoleId.Value} does not exist.");
                user.RoleId = dto.RoleId.Value;
            }

            if (dto.Phone != null) user.Phone = dto.Phone;
            if (dto.Address != null) user.Address = dto.Address;
            if (dto.ContractType.HasValue) user.ContractType = dto.ContractType.Value;
            if (dto.ContractEndDate.HasValue) user.ContractEndDate = DateTime.SpecifyKind(dto.ContractEndDate.Value.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            if (dto.BaseSalary.HasValue) user.BaseSalary = dto.BaseSalary.Value;
            if (dto.Category != null) user.Category = dto.Category;
            if (dto.PositionTitle != null) user.PositionTitle = dto.PositionTitle;
            user.IsHeadOfFamily = dto.IsHeadOfFamily;
            
            await _db.SaveChangesAsync();
            return await MapToResponseAsync(id);
        }

        public async Task<EmployeeResponseDTO> GetByIdAsync(int id) => await MapToResponseAsync(id);

        public async Task<IEnumerable<EmployeeResponseDTO>> GetAllAsync(int? departmentId = null, int? agencyId = null)
        {
            var query = _db.Users
                .Include(u => u.Department)
                .Include(u => u.Agency)
                .Include(u => u.Manager)
                // Filter to users who are employees (e.g. have a department or explicitly configured)
                .Where(u => u.DepartmentId != null)
                .AsQueryable();

            if (departmentId.HasValue) query = query.Where(e => e.DepartmentId == departmentId);
            if (agencyId.HasValue) query = query.Where(e => e.AgencyId == agencyId);

            var employees = await query.ToListAsync();
            return employees.Select(MapToResponseDTO);
        }

        public async Task DeleteAsync(int id)
        {
            var user = await _db.Users.FindAsync(id)
                ?? throw new KeyNotFoundException($"Employee/User {id} not found.");
            
            // To delete an employee profile without removing the user login, we clear the HR fields
            user.BaseSalary = null;
            user.DepartmentId = null;
            user.AgencyId = null;
            user.PositionTitle = null;
            
            await _db.SaveChangesAsync();
        }

        public async Task<string> UploadPhotoAsync(int employeeId, IFormFile photo)
        {
            var user = await _db.Users.FindAsync(employeeId)
                ?? throw new KeyNotFoundException($"Employee not found.");

            var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "photos");
            Directory.CreateDirectory(uploadsDir);

            var ext = Path.GetExtension(photo.FileName);
            var fileName = $"emp_{employeeId}_{DateTime.UtcNow:yyyyMMddHHmmss}{ext}";
            var filePath = Path.Combine(uploadsDir, fileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            await photo.CopyToAsync(stream);

            user.PhotoPath = $"/uploads/photos/{fileName}";
            await _db.SaveChangesAsync();

            return user.PhotoPath;
        }

        public async Task<OrgChartNodeDTO> GetOrgChartAsync()
        {
            var employees = await _db.Users
                .Include(e => e.Department)
                .Where(u => u.DepartmentId != null)
                .ToListAsync();

            // Find roots: employees with no manager
            var roots = employees.Where(e => e.ManagerId == null).ToList();

            OrgChartNodeDTO BuildNode(User emp)
            {
                var subordinates = employees.Where(e => e.ManagerId == emp.Id).ToList();
                return new OrgChartNodeDTO
                {
                    Id = emp.Id,
                    FullName = $"{emp.FirstName} {emp.LastName}",
                    PositionTitle = emp.PositionTitle ?? string.Empty,
                    DepartmentName = emp.Department?.Name ?? string.Empty,
                    PhotoUrl = emp.PhotoPath,
                    ManagerId = emp.ManagerId,
                    Subordinates = subordinates.Select(BuildNode).ToList()
                };
            }

            // If multiple roots, wrap in a virtual root; otherwise return the single root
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

        public async Task<IEnumerable<EmployeeHistoryResponseDTO>> GetHistoryAsync(int employeeId)
        {
            var history = await _db.EmployeeHistories
                .Where(h => h.UserId == employeeId)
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
                UserId = employeeId,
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

        // ─── Private helpers ─────────────────────────────────────────────────────

        private async Task<EmployeeResponseDTO> MapToResponseAsync(int id)
        {
            var user = await _db.Users
                .Include(e => e.Department)
                .Include(e => e.Agency)
                .Include(e => e.Manager)
                .FirstOrDefaultAsync(e => e.Id == id)
                ?? throw new KeyNotFoundException($"Employee {id} not found.");

            return MapToResponseDTO(user);
        }

        private static EmployeeResponseDTO MapToResponseDTO(User e) => new()
        {
            Id = e.Id,
            UserId = e.Id,
            FullName = $"{e.FirstName} {e.LastName}",
            FirstName = e.FirstName,
            LastName = e.LastName,
            CIN = e.CIN ?? string.Empty,
            DateOfBirth = e.DateOfBirth.HasValue ? DateOnly.FromDateTime(e.DateOfBirth.Value.ToDateTime(TimeOnly.MinValue)) : default,
            Gender = e.Gender?.ToString() ?? string.Empty,
            Phone = e.Phone,
            Address = e.Address,
            PhotoUrl = e.PhotoPath,
            HireDate = e.HireDate.HasValue ? DateOnly.FromDateTime(e.HireDate.Value) : default,
            ContractType = e.ContractType?.ToString() ?? string.Empty,
            ContractEndDate = e.ContractEndDate.HasValue ? DateOnly.FromDateTime(e.ContractEndDate.Value) : null,
            BaseSalary = e.BaseSalary ?? 0m,
            Category = e.Category,
            PositionTitle = e.PositionTitle ?? string.Empty,
            DepartmentId = e.DepartmentId ?? 0,
            DepartmentName = e.Department?.Name ?? string.Empty,
            AgencyId = e.AgencyId,
            AgencyName = e.Agency?.Name,
            ManagerId = e.ManagerId,
            ManagerName = e.Manager != null ? $"{e.Manager.FirstName} {e.Manager.LastName}" : null,
            CreatedAt = e.CreatedAt
        };
    }
}
