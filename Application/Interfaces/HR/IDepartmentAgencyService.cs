using ERP_Platform_API.Application.DTOs.HR.Department;
using ERP_Platform_API.Application.DTOs.HR.Agency;
using ERP_Platform_API.Application.DTOs.Common;

namespace ERP_Platform_API.Application.Interfaces.HR
{
    public interface IDepartmentService
    {
        Task<PagedResult<DepartmentResponseDTO>> GetAllAsync(DepartmentQueryParams query);
        Task<object> GetDepartmentsListAsync();
        Task<DepartmentResponseDTO> GetByIdAsync(int id);
        Task<object> CreateAsync(DepartmentCreateDTO dto);
        Task<object> UpdateAsync(int id, DepartmentUpdateDTO dto);
        Task<object> DeleteAsync(int id);
    }

    public interface IAgencyService
    {
        Task<PagedResult<AgencyResponseDTO>> GetAllAsync(AgencyQueryParams query);
        Task<AgencyResponseDTO> GetByIdAsync(int id);
        Task<object> GetAgenciesListAsync();
        Task<object> CreateAsync(AgencyCreateDTO dto);
        Task<object> UpdateAsync(int id, AgencyUpdateDTO dto);
        Task<object> DeleteAsync(int id);
    }
}
