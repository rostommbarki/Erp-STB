using ERP_Platform_API.Application.DTOs.HR.Employee;

namespace ERP_Platform_API.Application.Interfaces.HR
{
    public interface ICnssService
    {
        Task<object> AddCnssDetailsAsync(AddCnssDetailsDTO dto);
        Task<object> UpdateCnssDetailsAsync(UpdateCnssDetailsDTO dto);
        Task<object> DeleteCnssDetailsAsync(int id);
    }
}   