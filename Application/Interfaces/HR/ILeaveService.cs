using ERP_Platform_API.Application.DTOs.HR.Leave;
using Microsoft.AspNetCore.Http;

namespace ERP_Platform_API.Application.Interfaces.HR
{
    public interface ILeaveService
    {
        // Leave Types
        Task<IEnumerable<LeaveTypeResponseDTO>> GetLeaveTypesAsync();
        Task<LeaveTypeResponseDTO> CreateLeaveTypeAsync(LeaveTypeCreateDTO dto);

        // Requests
        Task<LeaveRequestResponseDTO> SubmitLeaveRequestAsync(int employeeId, LeaveRequestCreateDTO dto, IFormFile? justification);
        Task<LeaveRequestResponseDTO> GetLeaveRequestByIdAsync(int id);
        Task<IEnumerable<LeaveRequestResponseDTO>> GetAllLeaveRequestsAsync(int? employeeId = null, string? status = null);
        Task<LeaveRequestResponseDTO> ApproveByManagerAsync(int requestId, int managerId, LeaveRequestActionDTO dto);
        Task<LeaveRequestResponseDTO> ApproveByHRAsync(int requestId, int hrId, LeaveRequestActionDTO dto);
        Task<LeaveRequestResponseDTO> RejectLeaveAsync(int requestId, int actorId, LeaveRequestActionDTO dto);
        Task<LeaveRequestResponseDTO> CancelLeaveAsync(int requestId, int employeeId);

        // Balances
        Task<IEnumerable<LeaveBalanceSummaryDTO>> GetLeaveBalancesAsync(int employeeId, int? year = null);
        Task InitializeLeaveBalancesAsync(int employeeId, int year);

        // Calendar
        Task<IEnumerable<TeamCalendarEntryDTO>> GetTeamCalendarAsync(int departmentId, int? month = null, int? year = null);
    }
}
