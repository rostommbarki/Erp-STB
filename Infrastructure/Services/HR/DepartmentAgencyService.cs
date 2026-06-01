using ERP_Platform_API.Application.DTOs.HR.Department;
using ERP_Platform_API.Application.DTOs.HR.Agency;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Domain.Entities.HR;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.HR
{
    public class DepartmentService(AppDbContext db) : IDepartmentService
    {
        private readonly AppDbContext _db = db;

        public async Task<IEnumerable<DepartmentResponseDTO>> GetAllAsync()
        {
            var departments = await _db.Departments
                .Include(d => d.Manager)
                .Include(d => d.ParentDepartment)
                .Include(d => d.Employees)
                .ToListAsync();
            return departments.Select(MapToDTO);
        }

        public async Task<DepartmentResponseDTO> GetByIdAsync(int id)
        {
            var dept = await _db.Departments
                .Include(d => d.Manager)
                .Include(d => d.ParentDepartment)
                .Include(d => d.Employees)
                .FirstOrDefaultAsync(d => d.Id == id)
                ?? throw new KeyNotFoundException($"Department {id} not found.");
            return MapToDTO(dept);
        }

        public async Task<DepartmentResponseDTO> CreateAsync(DepartmentCreateDTO dto)
        {
            var dept = new Department
            {
                Name = dto.Name,
                Description = dto.Description,
                ParentDepartmentId = dto.ParentDepartmentId,
                ManagerId = dto.ManagerId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.Departments.Add(dept);
            await _db.SaveChangesAsync();

            // success response
            return await GetByIdAsync(dept.Id);
        }

        public async Task<DepartmentResponseDTO> UpdateAsync(int id, DepartmentUpdateDTO dto)
        {
            var dept = await _db.Departments.FindAsync(id)
                ?? throw new KeyNotFoundException($"Department {id} not found.");
            if (dto.Name != null) dept.Name = dto.Name;
            if (dto.Description != null) dept.Description = dto.Description;
            if (dto.ParentDepartmentId.HasValue) dept.ParentDepartmentId = dto.ParentDepartmentId;
            if (dto.ManagerId.HasValue) dept.ManagerId = dto.ManagerId;

            await _db.SaveChangesAsync();

            // success response
            return await GetByIdAsync(id);
        }

        public async Task<object> DeleteAsync(int id)
        {
            var dept = await _db.Departments.FindAsync(id)
                ?? throw new KeyNotFoundException($"Department {id} not found.");

            _db.Departments.Remove(dept);

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Department deleted successfully"
            };
        }

        private static DepartmentResponseDTO MapToDTO(Department d) => new()
        {
            Id = d.Id,
            Name = d.Name,
            Description = d.Description,
            ParentDepartmentId = d.ParentDepartmentId,
            ParentDepartmentName = d.ParentDepartment?.Name,
            ManagerId = d.ManagerId,
            ManagerName = d.Manager != null ? $"{d.Manager.User.FirstName} {d.Manager.User.LastName}" : null,
            EmployeeCount = d.Employees?.Count ?? 0,
            CreatedAt = d.CreatedAt
        };
    }

    public class AgencyService(AppDbContext db) : IAgencyService
    {
        private readonly AppDbContext _db = db;

        public async Task<IEnumerable<AgencyResponseDTO>> GetAllAsync()
        {
            var agencies = await _db.Agencies.Include(a => a.Employees).ToListAsync();
            return agencies.Select(MapToDTO);
        }

        public async Task<AgencyResponseDTO> GetByIdAsync(int id)
        {
            var agency = await _db.Agencies
                .Include(a => a.Employees)
                .FirstOrDefaultAsync(a => a.Id == id)
                ?? throw new KeyNotFoundException($"Agency {id} not found.");

            return MapToDTO(agency);
        }

        public async Task<object> CreateAsync(AgencyCreateDTO dto)
        {
            var agency = new Agency
            {
                Name = dto.Name,
                Address = dto.Address,
                City = dto.City,
                Phone = dto.Phone,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            
            _db.Agencies.Add(agency);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Agency created successfully",
                data = new
                {
                    agency.Id
                }
            };
        }

        public async Task<object> UpdateAsync(int id, AgencyUpdateDTO dto)
        {
            var agency = await _db.Agencies.FindAsync(id)
                ?? throw new KeyNotFoundException($"Agency {id} not found.");

            if (dto.Name != null) agency.Name = dto.Name;
            if (dto.Address != null) agency.Address = dto.Address;
            if (dto.City != null) agency.City = dto.City;
            if (dto.Phone != null) agency.Phone = dto.Phone;

            await _db.SaveChangesAsync();

            var agencyForResponse = await GetByIdAsync(agency.Id);

            // success response
            return new
            {
                success = true,
                message = "Agency updated successfully",
                data = agencyForResponse
            };
        }

        public async Task<object> DeleteAsync(int id)
        {
            var agency = await _db.Agencies.FindAsync(id)
                ?? throw new KeyNotFoundException($"Agency {id} not found.");

            _db.Agencies.Remove(agency);

            await _db.SaveChangesAsync();

            // success repsonse
            return new
            {
                success = true,
                message = "Agency deleted successfully"
            };
        }

        private static AgencyResponseDTO MapToDTO(Agency a) => new()
        {
            Id = a.Id,
            Name = a.Name,
            Address = a.Address,
            City = a.City,
            Phone = a.Phone,
            EmployeeCount = a.Employees?.Count ?? 0,
            CreatedAt = a.CreatedAt
        };
    }
}
