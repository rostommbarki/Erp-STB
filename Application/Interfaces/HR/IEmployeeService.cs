using ERP_Platform_API.Application.DTOs.HR.Employee;
using Microsoft.AspNetCore.Http;

namespace ERP_Platform_API.Application.Interfaces.HR
{
    public interface IEmployeeService
    {
        Task<EmployeeResponseDTO> CreateEmployeeAsync(EmployeeCreateDTO dto);
        Task<EmployeeResponseDTO> UpdateEmployeeAsync(int id, EmployeeUpdateDTO dto);
        Task<EmployeeResponseDTO> GetByIdAsync(int id);
        Task<IEnumerable<EmployeeResponseDTO>> GetAllAsync(int? departmentId = null, int? agencyId = null);
        Task DeleteAsync(int id);
        Task<string> UploadPhotoAsync(int employeeId, IFormFile photo);
        Task<OrgChartNodeDTO> GetOrgChartAsync();
        Task<IEnumerable<EmployeeHistoryResponseDTO>> GetHistoryAsync(int employeeId);
        Task AddHistoryAsync(int employeeId, EmployeeHistoryCreateDTO dto);
    }

    public class EmployeeHistoryCreateDTO
    {
        public ERP_Platform_API.Application.Enums.HR.EmployeeHistoryType ChangeType { get; set; }
        public string? PreviousValue { get; set; }
        public string? NewValue { get; set; }
        public DateTime EffectiveDate { get; set; }
        public string? Note { get; set; }
    }
}
