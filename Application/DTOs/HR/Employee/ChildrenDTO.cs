namespace ERP_Platform_API.Application.DTOs.HR.Employee
{
    public class AddChildrenDTO
    {
        public int EmployeeId { get; set; }
        public int ChildTypeId { get; set; }
        public DateOnly BirthDate { get; set; }
        public bool InCharge { get; set; }
    }

    public class UpdateChildDTO
    {
        public int? EmployeeId { get; set; }
        public int ChildTypeId { get; set; }
        public DateOnly BirthDate { get; set; }
        public bool InCharge { get; set; }
    }
}