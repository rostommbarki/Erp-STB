using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Domain.Entities.HR;

namespace ERP_Platform_API.Domain.Entities
{
    public class Child : BaseEntity
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public ChildType Type { get; set; }
        public DateOnly BirthDate { get; set; }
        public Boolean InCharge { get; set; } = false;

        // Navigation properties
        public Employee Employee { get; set; } = null!;
    }
}