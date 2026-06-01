namespace ERP_Platform_API.Application.DTOs.HR.Agency
{
    public class AgencyCreateDTO
    {
        public required string Name { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? Phone { get; set; }
    }

    public class AgencyUpdateDTO
    {
        public string? Name { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? Phone { get; set; }
    }

    public class AgencyQueryParams
    {
        private const int MaxPageSize = 50;
        private int _pageSize = 10;

        public int PageNumber { get; set; } = 1;

        public int PageSize
        {
            get => _pageSize;
            // Prevent clients from requesting 10,000 rows at once
            set => _pageSize = value > MaxPageSize ? MaxPageSize : value;
        }

        // Filters — all optional
        public string? Search  { get; set; } // searches name, city, address
        public string? City    { get; set; } // exact city filter
        public string? OrderBy { get; set; } = "name"; // name | city | employeeCount | createdAt
        public bool    Desc    { get; set; } = false;
    }

    public class AgencyResponseDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? Phone { get; set; }
        public int EmployeeCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
