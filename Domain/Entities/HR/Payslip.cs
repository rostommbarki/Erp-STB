using ERP_Platform_API.Domain.Entities.Finance;

namespace ERP_Platform_API.Domain.Entities.HR
{
    public class Payslip : BaseEntity
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public int? JournalEntryId { get; set; }
        public int Month { get; set; }   // 1–12
        public int Year { get; set; }

        // Earning components
        public decimal BaseSalary { get; set; }
        public decimal OvertimePay { get; set; }

        // Deduction components
        public decimal AbsenceDeduction { get; set; }
        public decimal CnssEmployee { get; set; }     // 9.18%
        public decimal CnssEmployer { get; set; }     // 16.57%
        public decimal IrppAmount { get; set; }
        public decimal OtherDeductions { get; set; }

        // Computed totals
        public decimal GrossSalary { get; set; }
        public decimal NetSalary { get; set; }

        // Attendance summary snapshot
        public int WorkedDays { get; set; }
        public int AbsentDays { get; set; }
        public decimal OvertimeHours { get; set; }

        public string? PdfFilePath { get; set; }
        public bool IsGenerated { get; set; } = false;
        public bool IsPostedToGL { get; set; } = false;

        // Navigation
        public Employee Employee { get; set; } = null!;
        public JournalEntry? JournalEntry { get; set; }
    }
}
