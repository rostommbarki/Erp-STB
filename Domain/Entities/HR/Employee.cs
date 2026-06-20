using ERP_Platform_API.Application.Enums.HR;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Domain.Entities.HR
{
    [Index(nameof(CIN), IsUnique = true)]
    [Index(nameof(RegistrationNumber), IsUnique = true)]
    public class Employee : BaseEntity
    {
        public int Id { get; set; }
        public int UserId { get; set; }

        // ── Informations Personnelles ────────────────────────────────────────
        public string? CIN { get; set; }
        public DateOnly? DateOfBirth { get; set; }
        public string? PlaceOfBirth { get; set; }
        public Gender? Gender { get; set; }
        public string? Nationality { get; set; }
        public MaritalStatus? MaritalStatus { get; set; }
        public string? Phone { get; set; }
        public string? SecondPhone { get; set; }
        public string? PersonalEmail { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? PostalCode { get; set; }
        public string? PhotoPath { get; set; }
        public bool IsHeadOfFamily { get; set; } = false;
        public string? BloodType { get; set; }

        // ── Contact d'Urgence ────────────────────────────────────────────────
        public string? EmergencyContactName { get; set; }
        public string? EmergencyContactPhone { get; set; }
        public string? EmergencyContactRelation { get; set; }

        // ── Informations Bancaires ───────────────────────────────────────────
        public string? BankName { get; set; }
        public string? RIB { get; set; }

        // ── Informations Professionnelles ────────────────────────────────────
        public string? RegistrationNumber { get; set; }  // Matricule interne (ex: "EMP-2024-001")
        public DateTime? HireDate { get; set; }
        public ContractType? ContractType { get; set; }
        public DateTime? ContractEndDate { get; set; }
        public decimal? BaseSalary { get; set; }
        public string? Category { get; set; }
        public string? PositionTitle { get; set; }
        public string? Grade { get; set; }               // Échelon/Grade (ex: "Cadre A2")
        public int? Echelon { get; set; }                // Numéro d'échelon dans la grille
        public EmploymentStatus EmploymentStatus { get; set; } = EmploymentStatus.Active;

        // ── Qualifications ───────────────────────────────────────────────────
        public QualificationLevel? QualificationLevel { get; set; }
        public string? Diploma { get; set; }             // Intitulé du diplôme
        public string? Specialization { get; set; }      // Spécialisation / domaine
        public int? YearsOfExperience { get; set; }
        public string? PreviousEmployer { get; set; }

        // ── Affectation ──────────────────────────────────────────────────────
        public int? DepartmentId { get; set; }
        public Department? Department { get; set; }

        public int? AgencyId { get; set; }
        public Agency? Agency { get; set; }

        public int? ManagerId { get; set; }
        public Employee? Manager { get; set; }

        // ── Navigation ──────────────────────────────────────────────────────
        public User User { get; set; } = null!;
        public ICollection<Contract> Contracts { get; set; } = new List<Contract>();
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