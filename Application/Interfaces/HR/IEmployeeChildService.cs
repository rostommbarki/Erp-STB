using ERP_Platform_API.Application.DTOs.HR.Employee;

namespace ERP_Platform_API.Application.Interfaces.HR
{
    public interface IEmployeeChildService
    {
        Task<object> AddEmployeeChildrenAsync(AddChildrenDTO dto);
        Task<object> GetEmployeeChildrenAsync(int userId);
        Task<object> GetChildByIdAsync(int childId);
        Task<object> UpdateEmployeeChildAsync(int childId, UpdateChildDTO dto);
        Task<object> DeleteEmployeeChildAsync(int ChildId);
    }
}