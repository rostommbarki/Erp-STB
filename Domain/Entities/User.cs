using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Domain.Entities
{
    [Index(nameof(Email), IsUnique = true)]
    [Index(nameof(CIN), IsUnique = true)]
    public class User : BaseEntity
    {
        public int Id { get; set; }
        public required string FirstName { get; set; }
        public required string LastName { get; set; }
        public required string Email { get; set; }
        public required string Password { get; set; }
        public int RoleId { get; set; }
        public bool IsApproved { get; set; } = false;
        public DateTime? EmailVerifiedAt { get; set; } = null;

        // Navigation Property
        public Role Role { get; set; } = null!;
        public ICollection<EmailVerification> EmailVerifications { get; set; } = null!;
        public ICollection<PasswordReset> PasswordResets { get; set; } = null!;

        // ─── HR Module Properties ──────────────────────────────────────────────────
        public string? CIN { get; set; }
        public DateOnly? DateOfBirth { get; set; }
        public string? Gender { get; set; } // Can use string or your Gender enum
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public DateTime? HireDate { get; set; }
        public ERP_Platform_API.Application.Enums.HR.ContractType? ContractType { get; set; }
        public DateTime? ContractEndDate { get; set; }
        public decimal? BaseSalary { get; set; }
        public string? Category { get; set; }
        public string? PositionTitle { get; set; }
        public int? DepartmentId { get; set; }
        public ERP_Platform_API.Domain.Entities.HR.Department? Department { get; set; }
        public int? AgencyId { get; set; }
        public ERP_Platform_API.Domain.Entities.HR.Agency? Agency { get; set; }
        public int? ManagerId { get; set; }
        public User? Manager { get; set; }
        public string? PhotoPath { get; set; }

        // Navigation for HR
        public ICollection<User> Subordinates { get; set; } = new List<User>();
        public ICollection<ERP_Platform_API.Domain.Entities.HR.EmployeeHistory> Histories { get; set; } = new List<ERP_Platform_API.Domain.Entities.HR.EmployeeHistory>();
        public ICollection<ERP_Platform_API.Domain.Entities.HR.LeaveBalance> LeaveBalances { get; set; } = new List<ERP_Platform_API.Domain.Entities.HR.LeaveBalance>();
        public ICollection<ERP_Platform_API.Domain.Entities.HR.LeaveRequest> LeaveRequests { get; set; } = new List<ERP_Platform_API.Domain.Entities.HR.LeaveRequest>();
        public ICollection<ERP_Platform_API.Domain.Entities.HR.AttendanceRecord> AttendanceRecords { get; set; } = new List<ERP_Platform_API.Domain.Entities.HR.AttendanceRecord>();
        public ICollection<ERP_Platform_API.Domain.Entities.HR.Payslip> Payslips { get; set; } = new List<ERP_Platform_API.Domain.Entities.HR.Payslip>();
        public ICollection<ERP_Platform_API.Domain.Entities.HR.EvaluationForm> EvaluationForms { get; set; } = new List<ERP_Platform_API.Domain.Entities.HR.EvaluationForm>();
        public ICollection<Child> Child { get; set; } = new List<Child>();
        public CNSS? CNSS { get; set; }
    }
}
