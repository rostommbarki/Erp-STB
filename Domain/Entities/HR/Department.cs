namespace ERP_Platform_API.Domain.Entities.HR
{
    public class Department : BaseEntity
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }

        // Self-referencing for org chart hierarchy
        public int? ParentDepartmentId { get; set; }
        public Department? ParentDepartment { get; set; }

        // Manager of this department (nullable — may not be assigned yet)
        public int? ManagerId { get; set; }
        public Employee? Manager { get; set; }

        // Navigation
        public ICollection<Department> SubDepartments { get; set; } = [];
        public ICollection<Employee> Employees { get; set; } = [];
    }
}
