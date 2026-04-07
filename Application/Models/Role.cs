using ERP_Platform_API.Domain.Entities;

namespace ERP_Platform_API.Application.Models
{
    public class Role : BaseEntity
    {
        public int Id { get; set; }
        public required string Name { get; set; }

        public ICollection<User> Users { get; set; } = [];
        public ICollection<RolePermission> RolePermissions { get; set; } = [];
    }
}
