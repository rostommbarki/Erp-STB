namespace ERP_Platform_API.Domain.Entities.HR
{
    public class Agency : BaseEntity
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? Phone { get; set; }

        // Navigation
        public ICollection<Employee> Employees { get; set; } = [];
    }
}
