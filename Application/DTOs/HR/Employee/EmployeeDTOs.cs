using ERP_Platform_API.Application.Enums.HR;

namespace ERP_Platform_API.Application.DTOs.HR.Employee
{
    // ═══════════════════════════════════════════════════════════════════════
    //  CREATE — all required fields for a new employee
    // ═══════════════════════════════════════════════════════════════════════
    public class EmployeeCreateDTO
    {
        // Account
        public int? RoleId { get; set; } // default to Employee
        public string Email { get; set; } = null!;
        public string Password { get; set; } = null!;
        public required string FirstName { get; set; }
        public required string LastName { get; set; }

        // ── Personal ─────────────────────────────────────────────────────
        public required string CIN { get; set; }
        public DateOnly DateOfBirth { get; set; }
        public string? PlaceOfBirth { get; set; }
        public Gender Gender { get; set; }
        public string? Nationality { get; set; }
        public MaritalStatus? MaritalStatus { get; set; }
        public string? Phone { get; set; }
        public string? SecondPhone { get; set; }
        public string? PersonalEmail { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? PostalCode { get; set; }
        public bool IsHeadOfFamily { get; set; }
        public string? BloodType { get; set; }

        // ── Emergency Contact ────────────────────────────────────────────
        public string? EmergencyContactName { get; set; }
        public string? EmergencyContactPhone { get; set; }
        public string? EmergencyContactRelation { get; set; }

        // ── Banking ──────────────────────────────────────────────────────
        public string? BankName { get; set; }
        public string? RIB { get; set; }

        // ── Professional ─────────────────────────────────────────────────
        public string? RegistrationNumber { get; set; }
        public DateOnly HireDate { get; set; }
        public ContractType ContractType { get; set; }
        public DateOnly? ContractEndDate { get; set; }
        public decimal BaseSalary { get; set; }
        public string? Category { get; set; }
        public required string PositionTitle { get; set; }
        public string? Grade { get; set; }
        public int? Echelon { get; set; }

        // ── Qualifications ───────────────────────────────────────────────
        public QualificationLevel? QualificationLevel { get; set; }
        public string? Diploma { get; set; }
        public string? Specialization { get; set; }
        public int? YearsOfExperience { get; set; }
        public string? PreviousEmployer { get; set; }

        // ── Assignment ───────────────────────────────────────────────────
        public int DepartmentId { get; set; }
        public int? AgencyId { get; set; }
        public int? ManagerId { get; set; }
        public bool IsApproved { get; set; } = true;
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  UPDATE — all fields are nullable (only provided fields are updated)
    // ═══════════════════════════════════════════════════════════════════════
    public class EmployeeUpdateDTO
    {
        // Account
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public int? RoleId { get; set; }

        // ── Personal ─────────────────────────────────────────────────────
        public string? Cin { get; set; }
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
        public bool? IsHeadOfFamily { get; set; }
        public string? BloodType { get; set; }

        // ── Emergency Contact ────────────────────────────────────────────
        public string? EmergencyContactName { get; set; }
        public string? EmergencyContactPhone { get; set; }
        public string? EmergencyContactRelation { get; set; }

        // ── Banking ──────────────────────────────────────────────────────
        public string? BankName { get; set; }
        public string? RIB { get; set; }

        // ── Professional ─────────────────────────────────────────────────
        public string? RegistrationNumber { get; set; }
        public DateTime? HireDate { get; set; }
        public ContractType? ContractType { get; set; }
        public DateOnly? ContractEndDate { get; set; }
        public decimal? BaseSalary { get; set; }
        public string? Category { get; set; }
        public string? PositionTitle { get; set; }
        public string? Grade { get; set; }
        public int? Echelon { get; set; }
        public EmploymentStatus? EmploymentStatus { get; set; }

        // ── Qualifications ───────────────────────────────────────────────
        public QualificationLevel? QualificationLevel { get; set; }
        public string? Diploma { get; set; }
        public string? Specialization { get; set; }
        public int? YearsOfExperience { get; set; }
        public string? PreviousEmployer { get; set; }

        // ── Assignment — null = unassign ─────────────────────────────────
        public int? DepartmentId { get; set; }
        public int? AgencyId { get; set; }
        public int? ManagerId { get; set; }
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  QUERY PARAMS — filtering and pagination for GET /employees
    // ═══════════════════════════════════════════════════════════════════════
    public class EmployeeQueryParams
    {
        private const int MaxPageSize = 50;
        private int _pageSize = 10;

        public int PageNumber { get; set; } = 1;
        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = value > MaxPageSize ? MaxPageSize : value;
        }

        // Full-text search — name, CIN, position, category, matricule
        public string? Search { get; set; }

        // Exact filters
        public int?              DepartmentId     { get; set; }
        public int?              AgencyId         { get; set; }
        public int?              ManagerId        { get; set; }
        public Gender?           Gender           { get; set; }
        public ContractType?     ContractType     { get; set; }
        public EmploymentStatus? EmploymentStatus { get; set; }

        // Sorting
        public string? OrderBy { get; set; } = "lastName";
        public bool    Desc    { get; set; } = false;
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  SELF-SERVICE — limited fields employees can update themselves
    // ═══════════════════════════════════════════════════════════════════════
    public class EmployeePersonalUpdateDTO
    {
        public string? Phone { get; set; }
        public string? SecondPhone { get; set; }
        public string? PersonalEmail { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? PostalCode { get; set; }
        public string? EmergencyContactName { get; set; }
        public string? EmergencyContactPhone { get; set; }
        public string? EmergencyContactRelation { get; set; }
        public string? BankName { get; set; }
        public string? RIB { get; set; }
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  RESPONSE — full employee profile returned by the API
    // ═══════════════════════════════════════════════════════════════════════
    public class EmployeeResponseDTO
    {
        public int Id { get; set; }
        public int? UserId { get; set; }

        // Account
        public string FullName { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        // ── Personal ─────────────────────────────────────────────────────
        public string CIN { get; set; } = string.Empty;
        public DateOnly? DateOfBirth { get; set; }
        public string? PlaceOfBirth { get; set; }
        public string Gender { get; set; } = string.Empty;
        public string? Nationality { get; set; }
        public string? MaritalStatus { get; set; }
        public string? Phone { get; set; }
        public string? SecondPhone { get; set; }
        public string? PersonalEmail { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? PostalCode { get; set; }
        public string? PhotoUrl { get; set; }
        public bool IsHeadOfFamily { get; set; }
        public string? BloodType { get; set; }

        // ── Emergency Contact ────────────────────────────────────────────
        public string? EmergencyContactName { get; set; }
        public string? EmergencyContactPhone { get; set; }
        public string? EmergencyContactRelation { get; set; }

        // ── Banking ──────────────────────────────────────────────────────
        public string? BankName { get; set; }
        public string? RIB { get; set; }

        // ── Professional ─────────────────────────────────────────────────
        public string? RegistrationNumber { get; set; }
        public DateOnly HireDate { get; set; }
        public string ContractType { get; set; } = string.Empty;
        public DateOnly? ContractEndDate { get; set; }
        public decimal BaseSalary { get; set; }
        public string? Category { get; set; }
        public string PositionTitle { get; set; } = string.Empty;
        public string? Grade { get; set; }
        public int? Echelon { get; set; }
        public string EmploymentStatus { get; set; } = string.Empty;

        // ── Qualifications ───────────────────────────────────────────────
        public string? QualificationLevel { get; set; }
        public string? Diploma { get; set; }
        public string? Specialization { get; set; }
        public int? YearsOfExperience { get; set; }
        public string? PreviousEmployer { get; set; }

        // ── Assignment ───────────────────────────────────────────────────
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int? AgencyId { get; set; }
        public string? AgencyName { get; set; }
        public int? ManagerId { get; set; }
        public string? ManagerName { get; set; }

        // Meta
        public bool? IsApproved { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  ORG CHART — hierarchical node for interactive org chart
    // ═══════════════════════════════════════════════════════════════════════
    public class OrgChartNodeDTO
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string PositionTitle { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string? PhotoUrl { get; set; }
        public int? ManagerId { get; set; }
        public List<OrgChartNodeDTO> Subordinates { get; set; } = [];
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  HISTORY — employee change history record
    // ═══════════════════════════════════════════════════════════════════════
    public class EmployeeHistoryResponseDTO
    {
        public int Id { get; set; }
        public string ChangeType { get; set; } = string.Empty;
        public string? PreviousValue { get; set; }
        public string? NewValue { get; set; }
        public DateTime EffectiveDate { get; set; }
        public string? Note { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
