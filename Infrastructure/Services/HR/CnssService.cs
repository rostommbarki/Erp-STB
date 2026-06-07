using ERP_Platform_API.Application.DTOs.HR.Employee;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Domain.Entities;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.HR
{
    public class CnssService(
        AppDbContext db
    ) : ICnssService
    {
        private readonly AppDbContext _db = db;

        // Add CNSS details to an employee
        public async Task<object> AddCnssDetailsAsync(AddCnssDetailsDTO dto)
        {
            var employee = await _db.Employees.FindAsync(dto.EmployeeId) 
                ?? throw new KeyNotFoundException("Employee not found");

            var existingSSN = await _db.CNSS.FirstOrDefaultAsync(c => c.SocialSecurityNumber == dto.SocialSecurityNumber);

            if (existingSSN != null)
            {
                throw new InvalidOperationException(
                    "This Social Security Number is already registered."
                );
            }

            var existing = await _db.CNSS.FirstOrDefaultAsync(c => c.EmployeeId == dto.EmployeeId);

            if (existing != null)
                throw new InvalidOperationException("CNSS details already exist for this employee.");

            var newCnssDetails = new CNSS
            {
                EmployeeId = dto.EmployeeId,
                SocialSecurityNumber = dto.SocialSecurityNumber,
                EmployerRegistrationNumber = dto.EmployerRegistrationNumber,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.CNSS.Add(newCnssDetails);
            await _db.SaveChangesAsync();

            // Success response
            return new
            {
                success = true,
                message = "CNSS details added successfully",
                data = new
                {
                    newCnssDetails.Id,
                    newCnssDetails.EmployeeId
                }
            };
        }

        // Get all CNSS of all Employees
        public async Task<object> GetAllCnssAsync()
        {
            var allCnss = await _db.CNSS
                .OrderBy(c => c.CreatedAt)
                .Select(c => new
                {
                    c.Id,
                    c.EmployeeId,
                    c.Employee.PhotoPath,
                    fullName = c.Employee.User.FirstName + " " + c.Employee.User.LastName,
                    c.Employee.PositionTitle,
                    c.SocialSecurityNumber,
                    c.EmployerRegistrationNumber,
                    c.CreatedAt,
                })
                .ToListAsync();

            // success response
            return new
            {
                success = true,
                total = allCnss.Count,
                data = allCnss
            };
        }

        // Get children of a specified employee
        public async Task<object> GetEmployeeCnssAsync(int employeeId)
        {
            var employee = await _db.Employees.FindAsync(employeeId)
                ?? throw new KeyNotFoundException("Employee not found.");

            var cnss = await _db.CNSS
                .Where(c => c.EmployeeId == employeeId)
                .OrderBy(c => c.CreatedAt)
                .Select(c => new
                {
                    c.Id,
                    c.EmployeeId,
                    c.SocialSecurityNumber,
                    c.EmployerRegistrationNumber,
                    c.CreatedAt,
                })
                .ToListAsync();

            // success response
            return new
            {
                success = true,
                data = cnss
            };
        }

        // Get a CNSS details by ID
        public async Task<object> GetCnssByIdAsync(int cnssId)
        {
            var cnss = await _db.CNSS
                .Include(c => c.Employee)
                    .ThenInclude(e => e.User)
                .Select(c => new
                {
                    c.Id,
                    c.EmployeeId,
                    c.SocialSecurityNumber,
                    c.EmployerRegistrationNumber,
                    c.CreatedAt,
                })
                .FirstOrDefaultAsync(c => c.Id == cnssId)
                ?? throw new KeyNotFoundException($"Cnss details not found.");

            // success response
            return new
            {
                success = true,
                data = cnss
            };
        }

        // Update a CNSS details
        public async Task<object> UpdateCnssDetailsAsync(int CnssId, UpdateCnssDetailsDTO dto)
        {
            var cnss = await _db.CNSS.FindAsync(CnssId)
                ?? throw new KeyNotFoundException("CNSS details not found");

            cnss.SocialSecurityNumber = dto.SocialSecurityNumber;
            cnss.EmployerRegistrationNumber = dto.EmployerRegistrationNumber;
            cnss.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "CNSS details updated successfully",
                data = new
                {
                    cnss.Id,
                    cnss.EmployeeId
                }
            };
        }

        // Delete CNSS details
        public async Task<object> DeleteCnssDetailsAsync(int id)
        {
            var cnss = await _db.CNSS.FindAsync(id)
                ?? throw new KeyNotFoundException("CNSS details not found");

            _db.CNSS.Remove(cnss);
            await _db.SaveChangesAsync();

            return new
            {
                success = true,
                message = "CNSS details deleted successfully!"
            };
        }
    }
}