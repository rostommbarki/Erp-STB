using ERP_Platform_API.Application.DTOs.HR.Department;
using ERP_Platform_API.Application.DTOs.HR.Agency;

namespace ERP_Platform_API.Application.Interfaces.HR
{
    public interface IDepartmentService
    {
        Task<IEnumerable<DepartmentResponseDTO>> GetAllAsync();
        Task<DepartmentResponseDTO> GetByIdAsync(int id);
        Task<DepartmentResponseDTO> CreateAsync(DepartmentCreateDTO dto);
        Task<DepartmentResponseDTO> UpdateAsync(int id, DepartmentUpdateDTO dto);
        Task<object> DeleteAsync(int id);
    }

    public interface IAgencyService
    {
        Task<IEnumerable<AgencyResponseDTO>> GetAllAsync();
        Task<AgencyResponseDTO> GetByIdAsync(int id);
        Task<AgencyResponseDTO> CreateAsync(AgencyCreateDTO dto);
        Task<AgencyResponseDTO> UpdateAsync(int id, AgencyUpdateDTO dto);
        Task<object> DeleteAsync(int id);
    }
}
