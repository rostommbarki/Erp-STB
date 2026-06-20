namespace ERP_Platform_API.Application.DTOs.HR.Payroll
{
    public class PayslipGenerateDTO
    {
        public int EmployeeId { get; set; }
        public int Month { get; set; }
        public int Year { get; set; }
        public decimal? ManualOvertimePay { get; set; }
        public decimal? ManualOtherDeductions { get; set; }
    }

    public class PayslipResponseDTO
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public string? EmployeePhotoUrl { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public string PositionTitle { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public int Month { get; set; }
        public int Year { get; set; }

        // Earnings
        public decimal BaseSalary { get; set; }
        public decimal OvertimePay { get; set; }
        public decimal TotalAllowances { get; set; }
        public string? SalaryComponentsJson { get; set; }
        public decimal GrossSalary { get; set; }

        // Deductions
        public decimal AbsenceDeduction { get; set; }
        public decimal CnssEmployee { get; set; }
        public decimal CnssEmployer { get; set; }
        public decimal IrppAmount { get; set; }
        public decimal OtherDeductions { get; set; }

        // Net
        public decimal NetSalary { get; set; }

        // Attendance snapshot
        public int WorkedDays { get; set; }
        public int AbsentDays { get; set; }
        public decimal OvertimeHours { get; set; }

        public bool IsGenerated { get; set; }
        public string? PdfUrl { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class PayrollSummaryDTO
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public int TotalEmployees { get; set; }
        public decimal TotalGrossSalary { get; set; }
        public decimal TotalCnssEmployee { get; set; }
        public decimal TotalCnssEmployer { get; set; }
        public decimal TotalIrpp { get; set; }
        public decimal TotalNetSalary { get; set; }
        public List<PayslipResponseDTO> Payslips { get; set; } = [];
    }
}
