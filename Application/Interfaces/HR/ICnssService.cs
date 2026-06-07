using ERP_Platform_API.Application.DTOs.HR.Employee;

namespace ERP_Platform_API.Application.Interfaces.HR
{
    public interface ICnssService
    {
        Task<object> AddCnssDetailsAsync(AddCnssDetailsDTO dto);
        Task<object> GetAllCnssAsync();
        Task<object> GetEmployeeCnssAsync(int employeeId);
        Task<object> GetCnssByIdAsync(int cnssId);
        Task<object> UpdateCnssDetailsAsync(int CnssId, UpdateCnssDetailsDTO dto);
        Task<object> DeleteCnssDetailsAsync(int id);
    }
}   