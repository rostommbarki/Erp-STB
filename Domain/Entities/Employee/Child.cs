using ERP_Platform_API.Application.Enums.HR;

namespace ERP_Platform_API.Domain.Entities
{
    public class Child : BaseEntity
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public ChildType Type { get; set; }
        public DateOnly BirthDate { get; set; }
        public Boolean InCharge { get; set; } = false;

        // Navigation properties
        public User User { get; set; } = null!;
    }
}