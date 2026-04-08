using ERP_Platform_API.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Application.Models
{
    [Index (nameof(Id), IsUnique = true)]
    public class Role : BaseEntity
    {
        public int Id { get; set; }
        public required string Name { get; set; }

        public ICollection<User> Users { get; set; } = [];
        public ICollection<RolePermission> RolePermissions { get; set; } = [];
    }
}
