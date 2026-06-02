using ERP_Platform_API.Application.Enums.HR;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Domain.Entities.HR
{
    [Index(nameof(CIN), IsUnique = true)]
    public class Employee : BaseEntity
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        // HR Module Properties 
        public string? CIN { get; set; }
        public DateOnly? DateOfBirth { get; set; }
        public Gender? Gender { get; set; } // Can use string or your Gender enum
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public DateTime? HireDate { get; set; }
        public ContractType? ContractType { get; set; }
        public DateTime? ContractEndDate { get; set; }
        public decimal? BaseSalary { get; set; }
        public string? Category { get; set; }
        public string? PositionTitle { get; set; }

        // Department FK
        public int? DepartmentId { get; set; }
        public Department? Department { get; set; }

        // Agency FK
        public int? AgencyId { get; set; }
        public Agency? Agency { get; set; }

        // Manager FK
        public int? ManagerId { get; set; }
        public Employee? Manager { get; set; }
        
        public string? PhotoPath { get; set; }
        public bool IsHeadOfFamily { get; set; } = false;

        // Navigation for HR
        public User User { get; set; } = null!;
        public ICollection<Employee> Subordinates { get; set; } = new List<Employee>();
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