using ERP_Platform_API.Application.DTOs.HR.Employee;
using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Domain.Entities;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Any;

namespace ERP_Platform_API.Infrastructure.Services.HR
{
    public class EmployeeChildService(AppDbContext db) : IEmployeeChildService
    {
        private readonly AppDbContext _db = db;

        // Create a new child for an employee
        public async Task<object> AddEmployeeChildrenAsync(AddChildrenDTO dto)
        {
            // Check employee exists
            var employee = await _db.Employees
                .Include(u => u.Child)
                .FirstOrDefaultAsync(u => u.Id == dto.EmployeeId)
                ?? throw new KeyNotFoundException("Employee not found.");

            // Child Count
            int childCount = employee.Child.Count;

            // Limit children number to 4
            if(childCount >= 4)
            {
                throw new BadHttpRequestException("Employee cannot have more than 4 children");
            }

            if (dto.BirthDate >= DateOnly.FromDateTime(DateTime.UtcNow))
                throw new ArgumentException("Birth date cannot be today or in the future.");

            if (dto.BirthDate < DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-30)))
                throw new ArgumentException("Birth date is not realistic.");

            if (!Enum.IsDefined(typeof(ChildType), dto.ChildTypeId))
                throw new ArgumentException("Invalid child type.");

            // Build child record
            var child = new Child
            {
                EmployeeId = dto.EmployeeId,
                Type = (ChildType)dto.ChildTypeId,
                BirthDate = dto.BirthDate,
                InCharge = dto.InCharge,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

            _db.Child.Add(child);
            await _db.SaveChangesAsync();

            // Success response
            return new
            {
                success = true,
                message = "Child added successfully !",
                data = new
                {
                    child.Id,
                    child.EmployeeId,
                    Type = child.Type.ToString(),
                    child.BirthDate,
                    child.InCharge
                }
            };
        }

        // Get children of a specified employee
        public async Task<object> GetEmployeeChildrenAsync(int employeeId)
        {
            var employee = await _db.Employees.FindAsync(employeeId)
                ?? throw new KeyNotFoundException("Employee not found.");

            var children = await _db.Child
                .Where(c => c.EmployeeId == employeeId)
                .OrderBy(c => c.BirthDate)
                .Select(c => new
                {
                    c.Id,
                    c.EmployeeId,
                    Type = c.Type.ToString(),
                    c.BirthDate,
                    c.InCharge
                })
                .ToListAsync();

            // success response
            return new
            {
                success = true,
                total = children.Count,
                data = children
            };
        }

        // Get a Child by ID
        public async Task<object> GetChildByIdAsync(int childId)
        {
            var child = await _db.Child
                .FirstOrDefaultAsync(c => c.Id == childId)
                ?? throw new KeyNotFoundException($"Child not found.");

            // success response
            return new
            {
                data = child
            };
        }

        // Update a child record
        public async Task<object> UpdateEmployeeChildAsync(int childId, UpdateChildDTO dto)
        {
            // Validate birth date
            if (dto.BirthDate >= DateOnly.FromDateTime(DateTime.UtcNow))
                throw new ArgumentException("Birth date cannot be today or in the future.");

            if (dto.BirthDate < DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-30)))
                throw new ArgumentException("Birth date is not realistic.");

            // Validate child type
            if (!Enum.IsDefined(typeof(ChildType), dto.ChildTypeId))
                throw new ArgumentException("Invalid child type.");

            // find the child record
            var child = await _db.Child.FindAsync(childId)
                ?? throw new KeyNotFoundException("Child not found.");

            // Apply updates only if values have changed
            if (dto.EmployeeId != null)
            {
                var exists = await _db.Employees.AnyAsync(u => u.Id == dto.EmployeeId);

                if (!exists)
                    throw new KeyNotFoundException("Employee not found.");

                child.EmployeeId = dto.EmployeeId.Value;
            }
            child.Type = (ChildType)dto.ChildTypeId;
            child.BirthDate = dto.BirthDate;
            child.InCharge = dto.InCharge;
            child.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Child record updated successfully.",
                data = new
                {
                    child.Id,
                    child.EmployeeId,
                    Type = child.Type.ToString(),
                    child.BirthDate,
                    child.InCharge
                }
            };
        }

        // Delete a Child record method
        public async Task<object> DeleteEmployeeChildAsync(int ChildId)
        {
            var childToDelete = await _db.Child.FindAsync(ChildId)
                ?? throw new KeyNotFoundException("Child to delete not found");

            _db.Child.Remove(childToDelete);
            await _db.SaveChangesAsync();

            // success reponse
            return new
            {
                success = true,
                message = "Child deleted successfully !",
            };
        }
    }
}