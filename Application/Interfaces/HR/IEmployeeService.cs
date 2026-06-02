using ERP_Platform_API.Application.DTOs.Common;
using ERP_Platform_API.Application.DTOs.HR.Employee;
using ERP_Platform_API.Application.Enums.HR;
using Microsoft.AspNetCore.Http;

namespace ERP_Platform_API.Application.Interfaces.HR
{
    public interface IEmployeeService
    {
        Task<EmployeeResponseDTO> CreateEmployeeAsync(EmployeeCreateDTO dto);
        Task<object> UpdateEmployeeAsync(int id, EmployeeUpdateDTO dto);
        Task<EmployeeResponseDTO> GetByIdAsync(int id);
        Task<PagedResult<EmployeeResponseDTO>> GetAllAsync(EmployeeQueryParams query);
        Task<object> GetEmployeesListAsync();
        Task<object> DeleteAsync(int id);
        Task<string> UploadPhotoAsync(int employeeId, IFormFile photo);
        Task<OrgChartNodeDTO> GetOrgChartAsync();
        Task<IEnumerable<EmployeeHistoryResponseDTO>> GetHistoryAsync(int employeeId);
        Task AddHistoryAsync(int employeeId, EmployeeHistoryCreateDTO dto);
    }

    public class EmployeeHistoryCreateDTO
    {
        public EmployeeHistoryType ChangeType { get; set; }
        public string? PreviousValue { get; set; }
        public string? NewValue { get; set; }
        public DateTime EffectiveDate { get; set; }
        public string? Note { get; set; }
    }
}
