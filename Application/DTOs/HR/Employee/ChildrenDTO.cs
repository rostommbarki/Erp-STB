namespace ERP_Platform_API.Application.DTOs.HR.Employee
{
    public class AddChildrenDTO
    {
        public int UserId { get; set; }
        public int ChildTypeId { get; set; }
        public DateOnly BirthDate { get; set; }
        public Boolean InCharge { get; set; }
    }

    public class UpdateChildDTO
    {
        public int? UserId { get; set; }
        public int ChildTypeId { get; set; }
        public DateOnly BirthDate { get; set; }
        public bool InCharge { get; set; }
    }
}