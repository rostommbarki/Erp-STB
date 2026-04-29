namespace ERP_Platform_API.Application.DTOs.HR.Employee
{
    public class AddCnssDetailsDTO
    {
        public int UserId { get; set; }
        public required string SocialSecurityNumber { get; set; }
        public string? EmployerRegistrationNumber { get; set;}
    }

    public class UpdateCnssDetailsDTO
    {
        public int Id { get; set; }
        public string SocialSecurityNumber { get; set; } = string.Empty;
        public string? EmployerRegistrationNumber { get; set; }
    }
}