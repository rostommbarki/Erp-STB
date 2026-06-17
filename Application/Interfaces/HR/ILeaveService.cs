using ERP_Platform_API.Application.DTOs.HR.Leave;

namespace ERP_Platform_API.Application.Interfaces.HR
{
    public interface ILeaveService
    {
        // Leave Types
        Task<IEnumerable<LeaveTypeResponseDTO>> GetLeaveTypesAsync();
        Task<object> GetLeaveTypeByIdAsync(int typeId);
        Task<object> CreateLeaveTypeAsync(LeaveTypeCreateDTO dto);
        Task<object> UpdateLeaveTypeAsync(int id, LeaveTypeUpdateDTO dto);
        Task<object> DeleteLeaveTypeAsync(int id);

        // Requests
        Task<object> SubmitLeaveRequestAsync(int employeeId, LeaveRequestCreateDTO dto, IFormFile? justification);
        Task<LeaveRequestResponseDTO> GetLeaveRequestByIdAsync(int id);
        Task<IEnumerable<LeaveRequestResponseDTO>> GetAllLeaveRequestsAsync(int? employeeId = null, string? status = null);
        Task<IEnumerable<LeaveRequestResponseDTO>> GetAuthenticatedUserRequestsAsync(int employeeId);
        Task<object> UpdateLeaveRequestAsync(int requestId, int employeeId, UpdateLeaveRequestDTO dto, IFormFile? newJustification);
        Task<object> ApproveByManagerAsync(int requestId, int managerId, LeaveRequestActionDTO dto);
        Task<object> ApproveByHRAsync(int requestId, int hrId, LeaveRequestActionDTO dto);
        Task<object> RejectLeaveAsync(int requestId, int actorId, LeaveRequestActionDTO dto);
        Task<object> CancelLeaveAsync(int requestId, int employeeId);

        // Balances
        Task<IEnumerable<LeaveBalanceSummaryDTO>> GetLeaveBalancesAsync(int employeeId, int? year = null);
        Task InitializeLeaveBalancesAsync(int employeeId, int year);

        // Calendar
        Task<IEnumerable<TeamCalendarEntryDTO>> GetTeamCalendarAsync(int departmentId, int? month = null, int? year = null);
    }
}
