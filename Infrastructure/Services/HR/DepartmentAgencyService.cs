using ERP_Platform_API.Application.DTOs.HR.Department;
using ERP_Platform_API.Application.DTOs.HR.Agency;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Domain.Entities.HR;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using ERP_Platform_API.Application.DTOs.Common;

namespace ERP_Platform_API.Infrastructure.Services.HR
{
    public class DepartmentService(AppDbContext db) : IDepartmentService
    {
        private readonly AppDbContext _db = db;

        public async Task<PagedResult<DepartmentResponseDTO>> GetAllAsync(DepartmentQueryParams query)
        {
            var queryable = _db.Departments
                .Include(d => d.Employees)
                .Include(d => d.Manager)
                    .ThenInclude(m => m.User)
                .Include(d => d.ParentDepartment)
                .AsQueryable();

            // Filtering
            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var term = query.Search.Trim().ToLower();
                queryable = queryable.Where(d =>
                    d.Name.ToLower().Contains(term) ||
                    (d.Description != null && d.Description.ToLower().Contains(term)) ||
                    (d.Manager != null && (d.Manager.User.FirstName + " " + d.Manager.User.LastName).ToLower().Contains(term)) ||
                    (d.ParentDepartment != null && d.ParentDepartment.Name.ToLower().Contains(term))
                );
            }

            // Sorting
            queryable = query.OrderBy?.ToLower() switch
            {
                "employeecount" => query.Desc
                    ? queryable.OrderByDescending(d => d.Employees!.Count)
                    : queryable.OrderBy(d => d.Employees!.Count),
                "createdat" => query.Desc
                    ? queryable.OrderByDescending(d => d.CreatedAt)
                    : queryable.OrderBy(d => d.CreatedAt),
                _ => query.Desc
                    ? queryable.OrderByDescending(d => d.Name)
                    : queryable.OrderBy(d => d.Name),
            };

            // Pagination
            var totalCount = await queryable.CountAsync();

            var items = await queryable
                .Skip((query.PageNumber - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(d => MapToDTO(d))
                .ToListAsync();


            // success response
            return new PagedResult<DepartmentResponseDTO>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize,
            };
        }

        // Get all Departments (No pagination or filtering) -- used for select dropdowns
        public async Task<object> GetDepartmentsListAsync()
        {
            return await _db.Departments
                .OrderBy(d => d.Name)
                .ThenBy(d => d.CreatedAt)
                .Select(d => new {
                    d.Id,
                    d.Name
                })
                .ToListAsync();
        }

        public async Task<DepartmentResponseDTO> GetByIdAsync(int id)
        {
            var dept = await _db.Departments
                .Include(d => d.Manager)
                    .ThenInclude(m => m.User)
                .Include(d => d.ParentDepartment)
                .Include(d => d.Employees)
                .FirstOrDefaultAsync(d => d.Id == id)
                ?? throw new KeyNotFoundException($"Department {id} not found.");

            return MapToDTO(dept);
        }

        public async Task<object> CreateAsync(DepartmentCreateDTO dto)
        {
            var dept = new Department
            {
                Name = dto.Name,
                Description = dto.Description,
                ParentDepartmentId = dto.ParentDepartmentId ?? null,
                ManagerId = dto.ManagerId ?? null,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.Departments.Add(dept);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Department created successfully"
            };
        }

        public async Task<object> UpdateAsync(int id, DepartmentUpdateDTO dto)
        {
            var dept = await _db.Departments.FindAsync(id)
                ?? throw new KeyNotFoundException($"Department {id} not found.");


            dept.Name = dto.Name ?? dept.Name;
            dept.Description = dto.Description ?? dept.Description;
            dept.ParentDepartmentId = dto.ParentDepartmentId;
            dept.ManagerId = dto.ManagerId;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Department updated successfully",
                data = await GetByIdAsync(id)
            };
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


    /*_________________________________________

        Agencies Service
      _________________________________________
    */
    public class AgencyService(AppDbContext db) : IAgencyService
    {
        private readonly AppDbContext _db = db;

        public async Task<PagedResult<AgencyResponseDTO>> GetAllAsync(AgencyQueryParams query)
        {
            var queryable = _db.Agencies
                .Include(a => a.Employees)
                .AsQueryable();

            // Filtering

            // Full-text search across name, city, and address
            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var term = query.Search.Trim().ToLower();
                queryable = queryable.Where(a =>
                    a.Name.ToLower().Contains(term) ||
                    (a.City != null    && a.City.ToLower().Contains(term)) ||
                    (a.Address != null && a.Address.ToLower().Contains(term))
                );
            }

            // Exact city filter
            if (!string.IsNullOrWhiteSpace(query.City))
            {
                var city = query.City.Trim().ToLower();
                queryable = queryable.Where(a =>
                    a.City != null && a.City.ToLower() == city
                );
            }

            // Sorting
            queryable = query.OrderBy?.ToLower() switch
            {
                "city" => query.Desc
                    ? queryable.OrderByDescending(a => a.City)
                    : queryable.OrderBy(a => a.City),

                "employeecount" => query.Desc
                    ? queryable.OrderByDescending(a => a.Employees!.Count)
                    : queryable.OrderBy(a => a.Employees!.Count),

                "createdat" => query.Desc
                    ? queryable.OrderByDescending(a => a.CreatedAt)
                    : queryable.OrderBy(a => a.CreatedAt),

                _ => query.Desc  // default: sort by name
                    ? queryable.OrderByDescending(a => a.Name)
                    : queryable.OrderBy(a => a.Name),
            };

            // Pagination
            var totalCount = await queryable.CountAsync();

            var items = await queryable
                .Skip((query.PageNumber - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(a => MapToDTO(a)) // project to DTO before materializing
                .ToListAsync();


            // success response
            return new PagedResult<AgencyResponseDTO>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize,
            };
        }

        public async Task<AgencyResponseDTO> GetByIdAsync(int id)
        {
            var agency = await _db.Agencies
                .Include(a => a.Employees)
                .FirstOrDefaultAsync(a => a.Id == id)
                ?? throw new KeyNotFoundException($"Agency {id} not found.");

            return MapToDTO(agency);
        }

        // Get all Agencies (No pagination or filtering) -- used for select dropdowns
        public async Task<object> GetAgenciesListAsync()
        {
            return await _db.Agencies
                .OrderBy(d => d.Name)
                .ThenBy(d => d.CreatedAt)
                .Select(d => new {
                    d.Id,
                    d.Name
                })
                .ToListAsync();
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
