using ERP_Platform_API.Entities;
using ERP_Platform_API.Models;

namespace ERP_Platform_API.Models
{
    public class RolePermission : BaseEntity
    {
        public int Id { get; set; }
        public int RoleId { get; set; }
        public int PermissionId { get; set; }

        public Role Role { get; set; } = null!;
        public Permission Permission { get; set; } = null!;
    }
}
