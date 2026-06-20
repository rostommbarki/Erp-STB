using ERP_Platform_API.Application.DTOs.HR.Payroll;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Application.Interfaces.Payroll;
using ERP_Platform_API.Domain.Entities.HR;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ERP_Platform_API.Infrastructure.Helpers;

namespace ERP_Platform_API.Infrastructure.Services.HR
{
    public class PayrollService(
        AppDbContext db,
        ICnssCalculator cnss,
        IIrppCalculator irpp,
        IFamilyDeductionCalculator family,
        IPayrollRuleService payrollRuleService
        ) : IPayrollService
    {
        private readonly AppDbContext _db = db;
        private readonly ICnssCalculator _cnss = cnss;
        private readonly IIrppCalculator _irpp = irpp;
        private readonly IFamilyDeductionCalculator _family = family;
        private readonly IPayrollRuleService _payrollRuleService = payrollRuleService;

        public async Task<PayslipResponseDTO> GeneratePayslipAsync(PayslipGenerateDTO dto)
        {
            var employee = await _db.Employees
                .Include(e => e.Department)
                .Include(e => e.Child)
                .Include(e => e.Contracts)
                    .ThenInclude(c => c.SalaryStructure)
                        .ThenInclude(s => s!.Components)
                .FirstOrDefaultAsync(e => e.Id == dto.EmployeeId)
                    ?? throw new KeyNotFoundException("Employee not found.");

            // Attendance 
            var attendanceRecords = await _db.AttendanceRecords
                .Where(a => a.EmployeeId == dto.EmployeeId
                        && a.Date.Year == dto.Year
                        && a.Date.Month == dto.Month)
                .ToListAsync();

            var workingDays = GetWorkingDaysInMonth(dto.Year, dto.Month);

            if (workingDays == 0)
                throw new InvalidOperationException("No working days in month.");

            // Approved Paid Leaves (Congés payés)
            var targetMonthStart = new DateOnly(dto.Year, dto.Month, 1);
            var targetMonthEnd = targetMonthStart.AddMonths(1).AddDays(-1);

            var approvedLeaves = await _db.LeaveRequests
                .Where(l => l.EmployeeId == dto.EmployeeId
                        && l.Status == Application.Enums.HR.LeaveStatus.ApprovedByHR
                        && l.StartDate <= targetMonthEnd
                        && l.EndDate >= targetMonthStart)
                .ToListAsync();

            decimal paidLeaveDays = 0m;
            foreach (var leave in approvedLeaves)
            {
                if (leave.StartDate >= targetMonthStart && leave.EndDate <= targetMonthEnd)
                {
                    paidLeaveDays += leave.TotalDays;
                }
                else
                {
                    // Approximation for cross-month leaves
                    var totalLeaveSpan = leave.EndDate.DayNumber - leave.StartDate.DayNumber + 1;
                    if (totalLeaveSpan > 0)
                    {
                        var overlapStart = leave.StartDate > targetMonthStart ? leave.StartDate : targetMonthStart;
                        var overlapEnd = leave.EndDate < targetMonthEnd ? leave.EndDate : targetMonthEnd;
                        var overlapSpan = overlapEnd.DayNumber - overlapStart.DayNumber + 1;
                        
                        paidLeaveDays += leave.TotalDays * ((decimal)overlapSpan / totalLeaveSpan);
                    }
                }
            }

            var daysPresent = attendanceRecords.Count;
            // Absences = Jours ouvrables - Pointages - Congés Payés Approuvés
            var calculatedAbsent = workingDays - daysPresent - (int)Math.Round(paidLeaveDays, 0);
            var daysAbsent = calculatedAbsent > 0 ? calculatedAbsent : 0;

            var overtimeMinutes = attendanceRecords.Sum(r => r.OvertimeMinutes);
            var overtimeHours = overtimeMinutes / 60m;

            // Salary Base Calculations
            var activeContract = employee.Contracts.FirstOrDefault(c => c.Status == Application.Enums.HR.ContractStatus.Active);
            var baseSalary = activeContract?.BaseSalary ?? employee.BaseSalary ?? 0m;

            var dailyRate = baseSalary / workingDays;
            var absenceDeduction = dailyRate * daysAbsent;

            // Fetch dynamic payroll rules
            var activeRules = await _payrollRuleService.GetActiveRulesSnapshotAsync();

            var overtimeRate = activeRules.ContainsKey("OVERTIME_WEEKDAY") ? activeRules["OVERTIME_WEEKDAY"].Value : 1.25m;

            var hourlyRate = baseSalary / (workingDays * 8);
            var overtimePay = dto.ManualOvertimePay 
                ?? (hourlyRate * (decimal)overtimeHours * overtimeRate);

            decimal grossSalary = baseSalary - absenceDeduction + overtimePay;
            decimal cnssBase = baseSalary;
            decimal totalAllowances = 0m;
            int? salaryStructureId = null;
            string? componentsJson = null;

            // Apply Salary Structure Components if available
            if (activeContract?.SalaryStructure != null)
            {
                salaryStructureId = activeContract.SalaryStructureId;
                var calculatedComponents = new List<object>();

                var sortedComponents = activeContract.SalaryStructure.Components.OrderBy(c => c.DisplayOrder).ToList();
                foreach (var comp in sortedComponents)
                {
                    decimal amount = 0m;
                    switch (comp.Method)
                    {
                        case Application.Enums.HR.CalculationMethod.FixedAmount:
                            amount = comp.Amount;
                            break;
                        case Application.Enums.HR.CalculationMethod.PercentOfBase:
                            amount = baseSalary * (comp.Amount / 100m);
                            break;
                        case Application.Enums.HR.CalculationMethod.PercentOfGross:
                            amount = grossSalary * (comp.Amount / 100m);
                            break;
                    }

                    calculatedComponents.Add(new
                    {
                        comp.Name,
                        Type = comp.Type.ToString(),
                        CalculatedAmount = amount,
                        comp.IsTaxable,
                        comp.IsSubjectToCnss
                    });

                    if (comp.Type == Application.Enums.HR.SalaryComponentType.Earning)
                    {
                        totalAllowances += amount;
                        grossSalary += amount;
                        if (comp.IsSubjectToCnss) cnssBase += amount;
                    }
                    else // Deduction
                    {
                        grossSalary -= amount;
                    }
                }
                componentsJson = System.Text.Json.JsonSerializer.Serialize(calculatedComponents);
            }

            // CNSS
            var (cnssEmployee, cnssEmployer) = _cnss.Calculate(cnssBase, activeRules);

            // Professional deduction
            var profDeductionRate = activeRules.ContainsKey("PROF_DEDUCTION") ? activeRules["PROF_DEDUCTION"].Value : 0.10m;
            var profDeductionCap = activeRules.ContainsKey("PROF_DEDUCTION") && activeRules["PROF_DEDUCTION"].Ceiling.HasValue 
                ? activeRules["PROF_DEDUCTION"].Ceiling.Value 
                : 2000m;

            var profDeduction = Math.Min(
                grossSalary * profDeductionRate,
                profDeductionCap / 12
            );

            // Taxable income
            var taxableMonthly = grossSalary - cnssEmployee - profDeduction;

            // Family deductions
            var annualFamilyDeduction = _family.CalculateAnnualDeduction(employee, activeRules);

            // IRPP (via calculator)
            var irpp = _irpp.CalculateMonthly(taxableMonthly, annualFamilyDeduction, activeRules);

            // Net salary
            var otherDeductions = dto.ManualOtherDeductions ?? 0m;

            var netSalary = grossSalary - cnssEmployee - irpp - otherDeductions;

            // Persist (Upsert)
            var existing = await _db.Payslips
                .FirstOrDefaultAsync(p => p.EmployeeId == dto.EmployeeId
                                    && p.Month == dto.Month
                                    && p.Year == dto.Year);

            if (existing != null)
            {
                UpdatePayslip(existing,
                    grossSalary, baseSalary,
                    absenceDeduction, overtimePay,
                    cnssEmployee, cnssEmployer,
                    irpp, otherDeductions, netSalary,
                    daysPresent, daysAbsent, overtimeHours,
                    totalAllowances, salaryStructureId, componentsJson);
            }
            else
            {
                var payslip = new Payslip
                {
                    EmployeeId = dto.EmployeeId,
                    Month = dto.Month,
                    Year = dto.Year,
                    BaseSalary = baseSalary,
                    AbsenceDeduction = Math.Round(absenceDeduction, 3),
                    OvertimePay = Math.Round(overtimePay, 3),
                    TotalAllowances = Math.Round(totalAllowances, 3),
                    SalaryStructureId = salaryStructureId,
                    SalaryComponentsJson = componentsJson,
                    GrossSalary = Math.Round(grossSalary, 3),
                    CnssEmployee = cnssEmployee,
                    CnssEmployer = cnssEmployer,
                    IrppAmount = Math.Round(irpp, 3),
                    OtherDeductions = otherDeductions,
                    NetSalary = Math.Round(netSalary, 3),
                    WorkedDays = daysPresent,
                    AbsentDays = daysAbsent,
                    OvertimeHours = overtimeHours,
                    IsGenerated = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _db.Payslips.Add(payslip);
            }

            await _db.SaveChangesAsync();

            var saved = await _db.Payslips
                .Include(p => p.Employee.User)
                .Include(p => p.Employee.Department)
                .FirstAsync(p => p.EmployeeId == dto.EmployeeId
                            && p.Month == dto.Month
                            && p.Year == dto.Year);

            return MapPayslipToDTO(saved);
        }
        
        public async Task<IEnumerable<PayslipResponseDTO>> GetPayslipsAsync(int? year = null, int? month = null)
        {
            // Default to current month/year if not provided
            var targetYear = year ?? DateTime.Today.Year;
            var targetMonth = month ?? DateTime.Today.Month;

            var payslips = await _db.Payslips
                .Include(p => p.Employee)
                .Include(p => p.Employee.User)
                .Include(e => e.Employee.Department)
                .Where(p => p.Year == targetYear && p.Month == targetMonth)
                .OrderBy(p => p.Employee.User.LastName)
                .ToListAsync();

            return payslips.Select(MapPayslipToDTO);
        }

        public async Task<PayslipResponseDTO> GetPayslipByIdAsync(int id)
        {
            var payslip = await _db.Payslips
                .Include(p => p.Employee)
                .Include(p => p.Employee.User)
                .Include(p => p.Employee.Department)
                .FirstOrDefaultAsync(p => p.Id == id)
                    ?? throw new KeyNotFoundException($"Payslip {id} not found.");

            return MapPayslipToDTO(payslip);
        }

        public async Task<IEnumerable<PayslipResponseDTO>> GetPayslipsByEmployeeAsync(int employeeId)
        {
            var payslips = await _db.Payslips
                    .Include(p => p.Employee)
                    .Include(p => p.Employee.User)
                    .Include(p => p.Employee.Department)
                    .Where(p => p.EmployeeId == employeeId)
                    .OrderByDescending(p => p.Year)
                    .ThenByDescending(p => p.Month)
                .ToListAsync();

            return payslips.Select(MapPayslipToDTO);
        }

        // Delete CNSS details
        public async Task<object> DeletePayslipAsync(int payslipId)
        {
            var payslip = await _db.Payslips.FindAsync(payslipId)
                ?? throw new KeyNotFoundException("Payslip to delete not found");

            _db.Payslips.Remove(payslip);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = "Payslip deleted successfully"
            };
        }

        public async Task<PayrollSummaryDTO> GetMonthlySummaryAsync(int year, int month)
        {
            var payslips = await _db.Payslips
                .Include(p => p.Employee)
                .ThenInclude(e => e.Department)
                .Where(p => p.Year == year && p.Month == month)
                .ToListAsync();

            return new PayrollSummaryDTO
            {
                Month = month,
                Year = year,
                TotalEmployees = payslips.Count,
                TotalGrossSalary = payslips.Sum(p => p.GrossSalary),
                TotalCnssEmployee = payslips.Sum(p => p.CnssEmployee),
                TotalCnssEmployer = payslips.Sum(p => p.CnssEmployer),
                TotalIrpp = payslips.Sum(p => p.IrppAmount),
                TotalNetSalary = payslips.Sum(p => p.NetSalary),
                Payslips = payslips.Select(MapPayslipToDTO).ToList()
            };
        }

        public async Task<byte[]> GeneratePayslipPdfAsync(int payslipId)
        {
            var payslip = await _db.Payslips
                .Include(p => p.Employee)
                .Include(p => p.Employee.User)
                .Include(p => p.Employee.Department)
                .FirstOrDefaultAsync(p => p.Id == payslipId)
                    ?? throw new KeyNotFoundException($"Payslip {payslipId} not found.");

            QuestPDF.Settings.License = LicenseType.Community;

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header().Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Text("BULLETIN DE PAIE")
                                .Bold().FontSize(18).FontColor(Colors.Blue.Darken3);
                            row.ConstantItem(150).AlignRight().Text(
                                $"{GetMonthName(payslip.Month)} {payslip.Year}")
                                .FontSize(12).FontColor(Colors.Grey.Darken1);
                        });
                        col.Item().PaddingTop(5).LineHorizontal(1).LineColor(Colors.Blue.Darken3);
                    });

                    page.Content().PaddingTop(20).Column(col =>
                    {
                        // Employee info section
                        col.Item().Background(Colors.Blue.Lighten5).Padding(10).Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text($"Employé : {payslip.Employee.User.FirstName} {payslip.Employee.User.LastName}").SemiBold();
                                c.Item().Text($"Poste : {payslip.Employee.PositionTitle}");
                                c.Item().Text($"Département : {payslip.Employee.Department?.Name}");
                            });
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text($"CIN : {payslip.Employee.CIN}");
                                c.Item().Text($"Date d'embauche : {payslip.Employee.HireDate:dd/MM/yyyy}");
                                c.Item().Text($"Période : {GetMonthName(payslip.Month)} {payslip.Year}");
                            });
                        });

                        col.Item().PaddingTop(15).Text("DÉTAIL DE LA RÉMUNÉRATION").SemiBold().FontSize(12);
                        col.Item().PaddingTop(5).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(1);
                            });

                            // Header
                            table.Header(header =>
                            {
                                header.Cell().Background(Colors.Blue.Darken3).Padding(5)
                                    .Text("Libellé").SemiBold().FontColor(Colors.White);
                                header.Cell().Background(Colors.Blue.Darken3).Padding(5).AlignRight()
                                    .Text("Montant (TND)").SemiBold().FontColor(Colors.White);
                            });

                            // Earnings
                            AddTableRow(table, "GAINS", "", isSection: true);
                            AddTableRow(table, "Salaire de base", $"{payslip.BaseSalary:F3}");
                            AddTableRow(table, "Heures supplémentaires", $"{payslip.OvertimePay:F3}");
                            AddTableRow(table, "Déduction absences", $"-{payslip.AbsenceDeduction:F3}", isNegative: true);
                            AddTableRow(table, "SALAIRE BRUT", $"{payslip.GrossSalary:F3}", isBold: true);

                            // Deductions
                            AddTableRow(table, "RETENUES", "", isSection: true);
                            AddTableRow(table, "CNSS", $"-{payslip.CnssEmployee:F3}", isNegative: true);
                            AddTableRow(table, "IRPP", $"-{payslip.IrppAmount:F3}", isNegative: true);
                            AddTableRow(table, "Autres retenues", $"-{payslip.OtherDeductions:F3}", isNegative: true);

                            // Net
                            AddTableRow(table, "SALAIRE NET À PAYER", $"{payslip.NetSalary:F3}", isBold: true, isNet: true);
                        });

                        // Attendance summary
                        col.Item().PaddingTop(15).Text("RÉCAPITULATIF PRÉSENCE").SemiBold().FontSize(12);
                        col.Item().PaddingTop(5).Row(row =>
                        {
                            row.RelativeItem().Background(Colors.Green.Lighten4).Padding(8).AlignCenter().Column(c =>
                            {
                                c.Item().Text($"{payslip.WorkedDays}").Bold().FontSize(20).FontColor(Colors.Green.Darken3);
                                c.Item().Text("Jours travaillés").FontSize(9);
                            });
                            row.ConstantItem(10);
                            row.RelativeItem().Background(Colors.Red.Lighten4).Padding(8).AlignCenter().Column(c =>
                            {
                                c.Item().Text($"{payslip.AbsentDays}").Bold().FontSize(20).FontColor(Colors.Red.Darken3);
                                c.Item().Text("Jours absents").FontSize(9);
                            });
                            row.ConstantItem(10);
                            row.RelativeItem().Background(Colors.Orange.Lighten4).Padding(8).AlignCenter().Column(c =>
                            {
                                c.Item().Text($"{payslip.OvertimeHours}").Bold().FontSize(20).FontColor(Colors.Orange.Darken3);
                                c.Item().Text("Heures sup.").FontSize(9);
                            });
                        });

                        // Employer charges info box
                        col.Item().PaddingTop(15).Background(Colors.Grey.Lighten4).Padding(10).Column(c =>
                        {
                            c.Item().Text("CHARGES PATRONALES (à titre informatif)").SemiBold().FontSize(9).FontColor(Colors.Grey.Darken2);
                            c.Item().PaddingTop(3).Text($"CNSS Employeur (16,57%) : {payslip.CnssEmployer:F3} TND")
                                .FontSize(9).FontColor(Colors.Grey.Darken1);
                        });
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Document généré automatiquement le ").FontSize(8).FontColor(Colors.Grey.Medium);
                        text.Span(DateTime.Now.ToString("dd/MM/yyyy HH:mm")).FontSize(8).FontColor(Colors.Grey.Medium);
                        text.Span(" — Confidentiel").FontSize(8).FontColor(Colors.Grey.Medium);
                    });
                });
            });

            var pdfBytes = document.GeneratePdf();

            // Save to disk
            var dir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "payslips");
            Directory.CreateDirectory(dir);
            var fileName = $"payslip_{payslip.EmployeeId}_{payslip.Year}_{payslip.Month:D2}.pdf";
            await File.WriteAllBytesAsync(Path.Combine(dir, fileName), pdfBytes);

            payslip.PdfFilePath = $"/uploads/payslips/{fileName}";
            await _db.SaveChangesAsync();

            return pdfBytes;
        }

        // Private helpers

        private static int GetWorkingDaysInMonth(int year, int month)
        {
            return HolidayHelper.GetWorkingDaysInMonth(year, month);
        }

        private static string GetMonthName(int month) => new DateTime(2000, month, 1).ToString("MMMM",
            new System.Globalization.CultureInfo("fr-FR"));

        private static void UpdatePayslip(Payslip p, decimal gross, decimal baseSalary,
            decimal absDeduction, decimal overtimePay, decimal cnssEmp, decimal cnssEmpr,
            decimal irpp, decimal otherDed, decimal net, 
            int workedDays, int absentDays, decimal overtimeHours,
            decimal totalAllowances, int? structureId, string? componentsJson)
        {
            p.GrossSalary = Math.Round(gross, 3);
            p.BaseSalary = baseSalary;
            p.AbsenceDeduction = Math.Round(absDeduction, 3);
            p.OvertimePay = Math.Round(overtimePay, 3);
            p.TotalAllowances = Math.Round(totalAllowances, 3);
            p.SalaryStructureId = structureId;
            p.SalaryComponentsJson = componentsJson;
            p.CnssEmployee = cnssEmp;
            p.CnssEmployer = cnssEmpr;
            p.IrppAmount = Math.Round(irpp, 3);
            p.OtherDeductions = otherDed;
            p.NetSalary = Math.Round(net, 3);
            p.WorkedDays = workedDays;
            p.AbsentDays = absentDays;
            p.OvertimeHours = overtimeHours;
            p.IsGenerated = true;
            p.UpdatedAt = DateTime.UtcNow;
        }

        private static void AddTableRow(TableDescriptor table, string label, string amount,
            bool isSection = false, bool isBold = false, bool isNegative = false, bool isNet = false)
        {
            var bgColor = isSection ? Colors.Blue.Lighten3 : (isNet ? Colors.Green.Lighten3 : Colors.White);
            var textColor = isNegative ? Colors.Red.Darken2 : Colors.Black;
            bool shouldBold = isBold || isSection;
            Color labelColor = isSection ? Colors.Blue.Darken4 : textColor;

            var labelStyle = table.Cell().Background(bgColor).Padding(4).Text(label)
                .FontSize(isSection ? 9 : 10)
                .FontColor(labelColor);
            if (shouldBold) labelStyle.Bold();

            var amountStyle = table.Cell().Background(bgColor).Padding(4).AlignRight().Text(amount)
                .FontSize(10)
                .FontColor(isSection ? Colors.Blue.Darken4 : textColor);
            if (shouldBold) amountStyle.Bold();
        }

        private static PayslipResponseDTO MapPayslipToDTO(Payslip p) => new()
        {
            Id = p.Id,
            EmployeeId = p.EmployeeId,
            EmployeeName = $"{p.Employee.User.FirstName} {p.Employee.User.LastName}",
            EmployeePhotoUrl = p.Employee.PhotoPath,
            DepartmentName = p.Employee.Department?.Name ?? string.Empty,
            PositionTitle = p.Employee.PositionTitle ?? string.Empty,
            Month = p.Month,
            Year = p.Year,

            BaseSalary = p.BaseSalary,
            OvertimePay = p.OvertimePay,
            TotalAllowances = p.TotalAllowances,
            SalaryComponentsJson = p.SalaryComponentsJson,
            GrossSalary = p.GrossSalary,

            AbsenceDeduction = p.AbsenceDeduction,
            CnssEmployee = p.CnssEmployee,
            CnssEmployer = p.CnssEmployer,
            IrppAmount = p.IrppAmount,
            OtherDeductions = p.OtherDeductions,

            NetSalary = p.NetSalary,

            WorkedDays = p.WorkedDays,
            AbsentDays = p.AbsentDays,
            OvertimeHours = p.OvertimeHours,

            IsGenerated = p.IsGenerated,
            PdfUrl = p.PdfFilePath,
            CreatedAt = p.CreatedAt
        };
    }
}
