using ERP_Platform_API.Entities;
using ERP_Platform_API.Models;

namespace ERP_Platform_API.Models
{
    public class Permission : BaseEntity
    {
        public int Id { get; set; }
        public required string Name { get; set; }

        public ICollection<RolePermission> RolePermissions { get; set; } = [];
    }
}