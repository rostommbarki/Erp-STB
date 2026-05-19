namespace ERP_Platform_API.Domain.Entities.HR
{
    public class AttendanceRecord : BaseEntity
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public DateOnly Date { get; set; }
        public TimeOnly? ClockIn { get; set; }
        public TimeOnly? ClockOut { get; set; }

        /// <summary>Minutes late relative to standard shift start (08:00)</summary>
        public int LateMinutes { get; set; } = 0;

        /// <summary>Minutes worked beyond standard shift end (17:00)</summary>
        public int OvertimeMinutes { get; set; } = 0;

        public string? Notes { get; set; }

        // Navigation
        public Employee Employee { get; set; } = null!;
    }
}
