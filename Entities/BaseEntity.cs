namespace ERP_Platform_API.Entities
{
    public abstract class BaseEntity
    {
        public required DateTime CreatedAt { get; set; }
        public required DateTime UpdatedAt { get; set; }
    }
}
