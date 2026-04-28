using ERP_Platform_API.Application.DTOs.HR.Employee;
using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Domain.Entities;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.HR
{
    public class EmployeeChildService(AppDbContext db) : IEmployeeChildService
    {
        private readonly AppDbContext _db = db;

        // Create a new child for an employee
        public async Task<object> AddEmployeeChildrenAsync(AddChildrenDTO dto)
        {
            if (dto.BirthDate >= DateOnly.FromDateTime(DateTime.UtcNow))
                throw new ArgumentException("Birth date cannot be today or in the future.");

            if (dto.BirthDate < DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-30)))
                throw new ArgumentException("Birth date is not realistic.");

            if (!Enum.IsDefined(typeof(ChildType), dto.ChildTypeId))
                throw new ArgumentException("Invalid child type.");

            // Check employee exists
            var employee = await _db.Users.FindAsync(dto.UserId)
                ?? throw new KeyNotFoundException("Employee not found.");

            // Build child record
            var child = new Child
            {
                UserId = dto.UserId,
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
                    child.UserId,
                    Type = child.Type.ToString(),
                    child.BirthDate,
                    child.InCharge
                }
            };
        }

        // Get children of a specified employee
        public async Task<object> GetEmployeeChildrenAsync(int userId)
        {
            var employee = await _db.Users.FindAsync(userId)
                ?? throw new KeyNotFoundException("Employee not found.");

            var children = await _db.Child
                .Where(c => c.UserId == userId)
                .OrderBy(c => c.BirthDate)
                .Select(c => new
                {
                    c.Id,
                    c.UserId,
                    Type = c.Type.ToString(),
                    c.BirthDate,
                    c.InCharge
                })
                .ToListAsync();

            return new
            {
                success = true,
                total = children.Count,
                data = children
            };
        }
    }
}