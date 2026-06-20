using ERP_Platform_API.Application.Enums;
using ERP_Platform_API.Application.Enums.HR;
using ERP_Platform_API.Domain.Entities;
using ERP_Platform_API.Domain.Entities.Finance;
using ERP_Platform_API.Domain.Entities.HR;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace ERP_Platform_API.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Permission> Permissions { get; set; }
        public DbSet<RolePermission> RolePermissions { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<EmailVerification> EmailVerifications { get; set; }

        public DbSet<PasswordReset> PasswordResets { get; set; }

        // ─── HR Module DbSets ─────────────────────────────────────────────────────
        public DbSet<Employee> Employees { get; set; }
        public DbSet<Contract> Contracts { get; set; }
        public DbSet<ContractAmendment> ContractAmendments { get; set; }
        public DbSet<SalaryStructure> SalaryStructures { get; set; }
        public DbSet<SalaryComponent> SalaryComponents { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<Agency> Agencies { get; set; }
        public DbSet<EmployeeHistory> EmployeeHistories { get; set; }
        public DbSet<LeaveType> LeaveTypes { get; set; }
        public DbSet<LeaveBalance> LeaveBalances { get; set; }
        public DbSet<LeaveRequest> LeaveRequests { get; set; }
        public DbSet<AttendanceRecord> AttendanceRecords { get; set; }
        public DbSet<Payslip> Payslips { get; set; }
        public DbSet<EvaluationTemplate> EvaluationTemplates { get; set; }
        public DbSet<EvaluationForm> EvaluationForms { get; set; }
        public DbSet<CNSS> CNSS { get; set; }
        public DbSet<Child> Child { get; set; }
        public DbSet<PayrollRule> PayrollRules { get; set; }

        /* --------- Finance --------- */
        public DbSet<AccountPlan> AccountPlans { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<JournalEntry> JournalEntries { get; set; }
        public DbSet<JournalEntryLine> JournalEntryLines { get; set; }
        public DbSet<Budget> Budgets { get; set; }
        public DbSet<BudgetLine> BudgetLines { get; set; }
        public DbSet<BudgetAlert> BudgetAlerts { get; set; }
        public DbSet<AccountMatching> AccountMatchings { get; set; }
        public DbSet<PeriodClosure> PeriodClosures { get; set; }
        public DbSet<ClosureChecklistItem> ClosureChecklistItems { get; set; }
        public DbSet<RegulatoryReport> RegulatoryReports { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Composite PK for junction table
            modelBuilder.Entity<RolePermission>()
                .HasKey(rp => new { rp.RoleId, rp.PermissionId });

            // Role → RolePermission
            modelBuilder.Entity<RolePermission>()
                .HasOne(rp => rp.Role)
                .WithMany(r => r.RolePermissions)
                .HasForeignKey(rp => rp.RoleId);

            // Permission → RolePermission
            modelBuilder.Entity<RolePermission>()
                .HasOne(rp => rp.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(rp => rp.PermissionId);

            modelBuilder.Entity<User>()
                .HasOne(u => u.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.RoleId);

            // Auth Support Configurations
            modelBuilder.Entity<RefreshToken>()
                .HasOne(rt => rt.User)
                .WithMany()
                .HasForeignKey(rt => rt.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<EmailVerification>()
                .HasOne(ev => ev.User)
                .WithMany(u => u.EmailVerifications)
                .HasForeignKey(ev => ev.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PasswordReset>()
                .HasOne(pr => pr.User)
                .WithMany(u => u.PasswordResets)
                .HasForeignKey(pr => pr.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Unique index on User email
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // Unique index on Role name
            modelBuilder.Entity<Role>()
                .HasIndex(r => r.Name)
                .IsUnique();

            // Unique index on Permission name
            modelBuilder.Entity<Permission>()
                .HasIndex(p => p.Name)
                .IsUnique();

            // Seed roles from enum
            var seedDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            modelBuilder.Entity<Role>().HasData(
                Enum.GetValues<UserRole>()
                    .Select(r => new Role
                    {
                        Id = (int)r,
                        Name = r.ToString(),
                        CreatedAt = seedDate,
                        UpdatedAt = seedDate
                    })
            );


            // HR Module Configurations
            modelBuilder.Entity<Employee>()
                .HasOne(e => e.User)
                .WithOne(u => u.Employee)
                .HasForeignKey<Employee>(e => e.UserId)
                .IsRequired(true)
                .OnDelete(DeleteBehavior.Cascade);

            // Unique index to enforce one-to-one at DB level
            modelBuilder.Entity<Employee>()
                .HasIndex(e => e.UserId)
                .IsUnique();

            modelBuilder.Entity<Department>()
                .HasOne(d => d.ParentDepartment)
                .WithMany(d => d.SubDepartments)
                .HasForeignKey(d => d.ParentDepartmentId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Department>()
                .HasOne(d => d.Manager)
                .WithMany()
                .HasForeignKey(d => d.ManagerId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Employee>()
                .HasOne(e => e.Department)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Employee>()
                .HasOne(e => e.Agency)
                .WithMany(a => a.Employees)
                .HasForeignKey(e => e.AgencyId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Employee>()
                .HasOne(e => e.Manager)
                .WithMany(e => e.Subordinates)
                .HasForeignKey(e => e.ManagerId)
                .OnDelete(DeleteBehavior.SetNull);

            // Child Employee relationship
            modelBuilder.Entity<Child>()
                .HasOne(c => c.Employee)
                .WithMany(u => u.Child)
                .HasForeignKey(c => c.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            // User CNSS relationship
            modelBuilder.Entity<CNSS>()
                .HasOne(c => c.Employee)
                .WithOne(u => u.CNSS)
                .HasForeignKey<CNSS>(c => c.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Employee>()
                .HasIndex(e => e.CIN)
                .IsUnique();

            modelBuilder.Entity<Employee>()
                .Property(e => e.BaseSalary).HasPrecision(18, 3);

            modelBuilder.Entity<EmployeeHistory>()
                .HasOne(h => h.Employee)
                .WithMany(e => e.Histories)
                .HasForeignKey(h => h.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LeaveBalance>()
                .HasOne(b => b.Employee)
                .WithMany(e => e.LeaveBalances)
                .HasForeignKey(b => b.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LeaveBalance>()
                .HasOne(b => b.LeaveType)
                .WithMany(lt => lt.Balances)
                .HasForeignKey(b => b.LeaveTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<LeaveBalance>()
                .HasIndex(b => new { b.EmployeeId, b.LeaveTypeId, b.Year }).IsUnique();

            modelBuilder.Entity<LeaveBalance>().Property(b => b.AllocatedDays).HasPrecision(6, 1);
            modelBuilder.Entity<LeaveBalance>().Property(b => b.UsedDays).HasPrecision(6, 1);
            modelBuilder.Entity<LeaveBalance>().Property(b => b.PendingDays).HasPrecision(6, 1);

            modelBuilder.Entity<LeaveRequest>()
                .HasOne(r => r.Employee)
                .WithMany(e => e.LeaveRequests)
                .HasForeignKey(r => r.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LeaveRequest>()
                .HasOne(r => r.LeaveType).WithMany(lt => lt.Requests).HasForeignKey(r => r.LeaveTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<LeaveRequest>()
                .HasOne(r => r.Manager).WithMany().HasForeignKey(r => r.ManagerId).OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<LeaveRequest>()
                .HasOne(r => r.HR).WithMany().HasForeignKey(r => r.HRId).OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<LeaveRequest>().Property(r => r.TotalDays).HasPrecision(6, 1);

            var ltSeedDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            modelBuilder.Entity<LeaveType>().HasData(
                new LeaveType { Id = 999, Name = "Congé annuel", AnnualAllowanceDays = 18, IsCarryForward = false, RequiresJustification = false, CreatedAt = ltSeedDate, UpdatedAt = ltSeedDate },
                new LeaveType { Id = 2, Name = "Congé maladie", AnnualAllowanceDays = 30, IsCarryForward = false, RequiresJustification = true, CreatedAt = ltSeedDate, UpdatedAt = ltSeedDate },
                new LeaveType { Id = 3, Name = "Congé exceptionnel", AnnualAllowanceDays = 7, IsCarryForward = false, RequiresJustification = true, CreatedAt = ltSeedDate, UpdatedAt = ltSeedDate },
                new LeaveType { Id = 4, Name = "Congé maternité", AnnualAllowanceDays = 30, IsCarryForward = false, RequiresJustification = true, CreatedAt = ltSeedDate, UpdatedAt = ltSeedDate }
            );

            modelBuilder.Entity<AttendanceRecord>()
                .HasOne(a => a.Employee)
                .WithMany(e => e.AttendanceRecords)
                .HasForeignKey(a => a.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<AttendanceRecord>()
                .HasIndex(a => new { a.EmployeeId, a.Date })
                .IsUnique();

            modelBuilder.Entity<Payslip>()
                .HasOne(p => p.Employee)
                .WithMany(e => e.Payslips)
                .HasForeignKey(p => p.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Payslip>()
                .HasOne(p => p.JournalEntry)
                .WithMany()
                .HasForeignKey(p => p.JournalEntryId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Payslip>()
                .HasIndex(p => new { p.EmployeeId, p.Month, p.Year })
                .IsUnique();

            foreach (var prop in new[] { nameof(Payslip.BaseSalary), nameof(Payslip.OvertimePay),
                nameof(Payslip.AbsenceDeduction), nameof(Payslip.CnssEmployee), nameof(Payslip.CnssEmployer),
                nameof(Payslip.IrppAmount), nameof(Payslip.OtherDeductions), nameof(Payslip.GrossSalary), nameof(Payslip.NetSalary) })
            {
                modelBuilder.Entity<Payslip>().Property(prop).HasPrecision(18, 3);
            }

            foreach (var prop in new[] { nameof(PayrollRule.Value), nameof(PayrollRule.MinThreshold), 
                nameof(PayrollRule.MaxThreshold), nameof(PayrollRule.Ceiling) })
            {
                modelBuilder.Entity<PayrollRule>().Property(prop).HasPrecision(18, 4);
            }

            var ruleSeedDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            modelBuilder.Entity<PayrollRule>().HasData(
                new PayrollRule { Id = 1, Code = "CNSS_EMPLOYEE", Name = "CNSS Part Salariale", Category = PayrollRuleCategory.CnssEmployee, Value = 0.0918m, Ceiling = null, EffectiveFrom = ruleSeedDate, DisplayOrder = 1, CreatedAt = ruleSeedDate, UpdatedAt = ruleSeedDate },
                new PayrollRule { Id = 2, Code = "CNSS_EMPLOYER", Name = "CNSS Part Patronale", Category = PayrollRuleCategory.CnssEmployer, Value = 0.1657m, Ceiling = null, EffectiveFrom = ruleSeedDate, DisplayOrder = 2, CreatedAt = ruleSeedDate, UpdatedAt = ruleSeedDate },
                new PayrollRule { Id = 3, Code = "IRPP_TRANCHE_0", Name = "IRPP Tranche 0 (0-5000)", Category = PayrollRuleCategory.Irpp, Value = 0.00m, MinThreshold = 0, MaxThreshold = 5000, EffectiveFrom = ruleSeedDate, DisplayOrder = 3, CreatedAt = ruleSeedDate, UpdatedAt = ruleSeedDate },
                new PayrollRule { Id = 4, Code = "IRPP_TRANCHE_1", Name = "IRPP Tranche 1 (5000-20000)", Category = PayrollRuleCategory.Irpp, Value = 0.15m, MinThreshold = 5000, MaxThreshold = 20000, EffectiveFrom = ruleSeedDate, DisplayOrder = 4, CreatedAt = ruleSeedDate, UpdatedAt = ruleSeedDate },
                new PayrollRule { Id = 5, Code = "IRPP_TRANCHE_2", Name = "IRPP Tranche 2 (20000-30000)", Category = PayrollRuleCategory.Irpp, Value = 0.25m, MinThreshold = 20000, MaxThreshold = 30000, EffectiveFrom = ruleSeedDate, DisplayOrder = 5, CreatedAt = ruleSeedDate, UpdatedAt = ruleSeedDate },
                new PayrollRule { Id = 6, Code = "IRPP_TRANCHE_3", Name = "IRPP Tranche 3 (30000-50000)", Category = PayrollRuleCategory.Irpp, Value = 0.30m, MinThreshold = 30000, MaxThreshold = 50000, EffectiveFrom = ruleSeedDate, DisplayOrder = 6, CreatedAt = ruleSeedDate, UpdatedAt = ruleSeedDate },
                new PayrollRule { Id = 7, Code = "IRPP_TRANCHE_4", Name = "IRPP Tranche 4 (50000+)", Category = PayrollRuleCategory.Irpp, Value = 0.35m, MinThreshold = 50000, MaxThreshold = null, EffectiveFrom = ruleSeedDate, DisplayOrder = 7, CreatedAt = ruleSeedDate, UpdatedAt = ruleSeedDate },
                new PayrollRule { Id = 8, Code = "PROF_DEDUCTION", Name = "Déduction Professionnelle", Category = PayrollRuleCategory.ProfessionalDeduction, Value = 0.10m, Ceiling = 2000m, EffectiveFrom = ruleSeedDate, DisplayOrder = 8, CreatedAt = ruleSeedDate, UpdatedAt = ruleSeedDate },
                new PayrollRule { Id = 9, Code = "FAMILY_HEAD", Name = "Déduction Chef de Famille", Category = PayrollRuleCategory.FamilyDeduction, Value = 300m, EffectiveFrom = ruleSeedDate, DisplayOrder = 9, CreatedAt = ruleSeedDate, UpdatedAt = ruleSeedDate },
                new PayrollRule { Id = 10, Code = "FAMILY_CHILD_1", Name = "Déduction Enfant 1", Category = PayrollRuleCategory.FamilyDeduction, Value = 100m, EffectiveFrom = ruleSeedDate, DisplayOrder = 10, CreatedAt = ruleSeedDate, UpdatedAt = ruleSeedDate },
                new PayrollRule { Id = 11, Code = "FAMILY_CHILD_2", Name = "Déduction Enfant 2", Category = PayrollRuleCategory.FamilyDeduction, Value = 100m, EffectiveFrom = ruleSeedDate, DisplayOrder = 11, CreatedAt = ruleSeedDate, UpdatedAt = ruleSeedDate },
                new PayrollRule { Id = 12, Code = "FAMILY_CHILD_3", Name = "Déduction Enfant 3", Category = PayrollRuleCategory.FamilyDeduction, Value = 100m, EffectiveFrom = ruleSeedDate, DisplayOrder = 12, CreatedAt = ruleSeedDate, UpdatedAt = ruleSeedDate },
                new PayrollRule { Id = 13, Code = "FAMILY_CHILD_4", Name = "Déduction Enfant 4+", Category = PayrollRuleCategory.FamilyDeduction, Value = 100m, EffectiveFrom = ruleSeedDate, DisplayOrder = 13, CreatedAt = ruleSeedDate, UpdatedAt = ruleSeedDate },
                new PayrollRule { Id = 14, Code = "OVERTIME_WEEKDAY", Name = "Taux Heures Sup (Semaine)", Category = PayrollRuleCategory.OvertimeRate, Value = 1.25m, EffectiveFrom = ruleSeedDate, DisplayOrder = 14, CreatedAt = ruleSeedDate, UpdatedAt = ruleSeedDate }
            );

            modelBuilder.Entity<EvaluationForm>()
                .HasOne(f => f.Template)
                .WithMany(t => t.EvaluationForms)
                .HasForeignKey(f => f.TemplateId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<EvaluationForm>()
                .HasOne(f => f.Employee)
                .WithMany(e => e.EvaluationForms)
                .HasForeignKey(f => f.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<EvaluationForm>()
                .HasOne(f => f.Evaluator)
                .WithMany()
                .HasForeignKey(f => f.EvaluatorId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<EvaluationForm>()
                .HasOne(f => f.HRValidator)
                .WithMany()
                .HasForeignKey(f => f.HRValidatorId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<EvaluationForm>()
                .HasIndex(f => new { f.EmployeeId, f.EvaluationYear }).IsUnique();

            modelBuilder.Entity<EvaluationForm>().Property(f => f.SelfEvalScore).HasPrecision(5, 2);
            modelBuilder.Entity<EvaluationForm>().Property(f => f.ManagerScore).HasPrecision(5, 2);
            modelBuilder.Entity<EvaluationForm>().Property(f => f.HRValidatedScore).HasPrecision(5, 2);


            /* --------- Finance --------- */
            modelBuilder.Entity<Account>()
                .HasOne(a => a.Parent)
                .WithMany(a => a.Children)
                .HasForeignKey(a => a.ParentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Unique account code per plan
            modelBuilder.Entity<Account>()
                .HasIndex(a => new { a.AccountPlanId, a.Code })
                .IsUnique();

            // JournalEntry → Lines
            modelBuilder.Entity<JournalEntryLine>()
                .HasOne(l => l.JournalEntry)
                .WithMany(e => e.Lines)
                .HasForeignKey(l => l.JournalEntryId)
                .OnDelete(DeleteBehavior.Cascade);

            // JournalEntryLine → Account
            modelBuilder.Entity<JournalEntryLine>()
                .HasOne(l => l.Account)
                .WithMany(a => a.JournalEntryLines)
                .HasForeignKey(l => l.AccountId)
                .OnDelete(DeleteBehavior.Restrict); // never delete an account that has entries

            // AccountMatching → Lines
            modelBuilder.Entity<JournalEntryLine>()
                .HasOne(l => l.Matching)
                .WithMany(m => m.Lines)
                .HasForeignKey(l => l.MatchingId)
                .OnDelete(DeleteBehavior.SetNull);

            // Account matchings
            modelBuilder.Entity<AccountMatching>()
                .HasOne(am => am.MatchedBy)
                .WithMany()
                .HasForeignKey(am => am.MatchedByUserId)
                .OnDelete(DeleteBehavior.Cascade); // change this to restrict

            // Budget → Department
            modelBuilder.Entity<Budget>()
                .HasOne(b => b.Department)
                .WithMany()
                .HasForeignKey(b => b.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull);

            // Budget → Agency
            modelBuilder.Entity<Budget>()
                .HasOne(b => b.Agency)
                .WithMany()
                .HasForeignKey(b => b.AgencyId)
                .OnDelete(DeleteBehavior.SetNull);

            // Decimal precision for financial fields — critical for accounting accuracy
            modelBuilder.Entity<JournalEntryLine>()
                .Property(l => l.Debit)
                .HasPrecision(18, 3); // 3 decimal places for Tunisian Dinar (millimes)

            modelBuilder.Entity<JournalEntryLine>()
                .Property(l => l.Credit)
                .HasPrecision(18, 3);

            modelBuilder.Entity<BudgetLine>()
                .Property(b => b.AllocatedAmount)
                .HasPrecision(18, 3);

            modelBuilder.Entity<BudgetLine>()
                .Property(b => b.ConsumedAmount)
                .HasPrecision(18, 3);

            modelBuilder.Entity<RegulatoryReport>()
                .HasOne(rr => rr.GeneratedBy)
                .WithMany()
                .HasForeignKey(rr => rr.GeneratedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }


        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var entries = ChangeTracker.Entries<BaseEntity>();

            foreach (var entry in entries)
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Entity.CreatedAt = DateTime.UtcNow;
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                }

                if (entry.State == EntityState.Modified)
                {
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                }
            }

            return await base.SaveChangesAsync(cancellationToken);
        }
    }
}
