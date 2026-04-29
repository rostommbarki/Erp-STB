using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Domain.Entities.HR;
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
        public ContractType? ContractType { get; set; }
        public DateTime? ContractEndDate { get; set; }
        public decimal? BaseSalary { get; set; }
        public string? Category { get; set; }
        public string? PositionTitle { get; set; }
        public int? DepartmentId { get; set; }
        public Department? Department { get; set; }
        public int? AgencyId { get; set; }
        public Agency? Agency { get; set; }
        public int? ManagerId { get; set; }
        public User? Manager { get; set; }
        public string? PhotoPath { get; set; }
        public Boolean IsHeadOfFamily { get; set; } = false;

        // Navigation for HR
        public ICollection<User> Subordinates { get; set; } = new List<User>();
        public ICollection<EmployeeHistory> Histories { get; set; } = new List<EmployeeHistory>();
        public ICollection<LeaveBalance> LeaveBalances { get; set; } = new List<LeaveBalance>();
        public ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();
        public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
        public ICollection<Payslip> Payslips { get; set; } = new List<Payslip>();
        public ICollection<EvaluationForm> EvaluationForms { get; set; } = new List<EvaluationForm>();
        public ICollection<Child> Child { get; set; } = new List<Child>();
        public CNSS? CNSS { get; set; }
    }
}
