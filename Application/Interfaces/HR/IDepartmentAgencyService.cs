using ERP_Platform_API.Application.DTOs.HR.Department;
using ERP_Platform_API.Application.DTOs.HR.Agency;
using ERP_Platform_API.Application.DTOs.Common;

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
        Task<PagedResult<AgencyResponseDTO>> GetAllAsync(AgencyQueryParams query);
        Task<AgencyResponseDTO> GetByIdAsync(int id);
        Task<object> CreateAsync(AgencyCreateDTO dto);
        Task<object> UpdateAsync(int id, AgencyUpdateDTO dto);
        Task<object> DeleteAsync(int id);
    }
}
