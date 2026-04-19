namespace ERP_Platform_API.Application.DTOs.HR.Department
{
    public class DepartmentCreateDTO
    {
        public required string Name { get; set; }
        public string? Description { get; set; }
        public int? ParentDepartmentId { get; set; }
        public int? ManagerId { get; set; }
    }

    public class DepartmentUpdateDTO
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public int? ParentDepartmentId { get; set; }
        public int? ManagerId { get; set; }
    }

    public class DepartmentResponseDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int? ParentDepartmentId { get; set; }
        public string? ParentDepartmentName { get; set; }
        public int? ManagerId { get; set; }
        public string? ManagerName { get; set; }
        public int EmployeeCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
