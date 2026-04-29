using ERP_Platform_API.Application.Enums;
using ERP_Platform_API.Domain.Entities;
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
        public DbSet<ERP_Platform_API.Domain.Entities.HR.Department> Departments { get; set; }
        public DbSet<ERP_Platform_API.Domain.Entities.HR.Agency> Agencies { get; set; }
        public DbSet<ERP_Platform_API.Domain.Entities.HR.EmployeeHistory> EmployeeHistories { get; set; }
        public DbSet<ERP_Platform_API.Domain.Entities.HR.LeaveType> LeaveTypes { get; set; }
        public DbSet<ERP_Platform_API.Domain.Entities.HR.LeaveBalance> LeaveBalances { get; set; }
        public DbSet<ERP_Platform_API.Domain.Entities.HR.LeaveRequest> LeaveRequests { get; set; }
        public DbSet<ERP_Platform_API.Domain.Entities.HR.AttendanceRecord> AttendanceRecords { get; set; }
        public DbSet<ERP_Platform_API.Domain.Entities.HR.Payslip> Payslips { get; set; }
        public DbSet<ERP_Platform_API.Domain.Entities.HR.EvaluationTemplate> EvaluationTemplates { get; set; }
        public DbSet<ERP_Platform_API.Domain.Entities.HR.EvaluationForm> EvaluationForms { get; set; }
        public DbSet<CNSS> CNSS { get; set; }
        public DbSet<Child> Child { get; set; }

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

            // Seed default Admin User
            modelBuilder.Entity<User>().HasData(new User
            {
                Id = 999,
                FirstName = "Admin",
                LastName = "SuperAdmin",
                Email = "admin@erp.com",
                Password = "$2a$11$KkVf2mXk2Mv.8E.IfK54b.xW3P26E/iCqU7lOItF8bI7Wn1Bq23Gq",
                RoleId = (int)UserRole.Admin,
                IsApproved = true,
                EmailVerifiedAt = seedDate,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            });

            // ── HR Module Configurations ─────────────────────────────────────────

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.Department>()
                .HasOne(d => d.ParentDepartment)
                .WithMany(d => d.SubDepartments)
                .HasForeignKey(d => d.ParentDepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.Department>()
                .HasOne(d => d.Manager)
                .WithMany()
                .HasForeignKey(d => d.ManagerId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<User>()
                .HasOne(e => e.Department)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<User>()
                .HasOne(e => e.Agency)
                .WithMany(a => a.Employees)
                .HasForeignKey(e => e.AgencyId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<User>()
                .HasOne(e => e.Manager)
                .WithMany(e => e.Subordinates)
                .HasForeignKey(e => e.ManagerId)
                .OnDelete(DeleteBehavior.SetNull);

            // Child Employee relationship
            modelBuilder.Entity<Child>()
                .HasOne(c => c.User)
                .WithMany(u => u.Child)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // User CNSS relationship
            modelBuilder.Entity<CNSS>()
                .HasOne(c => c.User)
                .WithOne(u => u.CNSS)
                .HasForeignKey<CNSS>(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<User>()
                .HasIndex(e => e.CIN)
                .IsUnique();

            modelBuilder.Entity<User>()
                .Property(e => e.BaseSalary).HasPrecision(18, 3);

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.EmployeeHistory>()
                .HasOne(h => h.User)
                .WithMany(e => e.Histories)
                .HasForeignKey(h => h.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.LeaveBalance>()
                .HasOne(b => b.User).WithMany(e => e.LeaveBalances).HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.LeaveBalance>()
                .HasOne(b => b.LeaveType).WithMany(lt => lt.Balances).HasForeignKey(b => b.LeaveTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.LeaveBalance>()
                .HasIndex(b => new { b.UserId, b.LeaveTypeId, b.Year }).IsUnique();

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.LeaveBalance>().Property(b => b.AllocatedDays).HasPrecision(6, 1);
            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.LeaveBalance>().Property(b => b.UsedDays).HasPrecision(6, 1);
            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.LeaveBalance>().Property(b => b.PendingDays).HasPrecision(6, 1);

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.LeaveRequest>()
                .HasOne(r => r.User).WithMany(e => e.LeaveRequests).HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.LeaveRequest>()
                .HasOne(r => r.LeaveType).WithMany(lt => lt.Requests).HasForeignKey(r => r.LeaveTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.LeaveRequest>()
                .HasOne(r => r.Manager).WithMany().HasForeignKey(r => r.ManagerId).OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.LeaveRequest>()
                .HasOne(r => r.HR).WithMany().HasForeignKey(r => r.HRId).OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.LeaveRequest>().Property(r => r.TotalDays).HasPrecision(6, 1);

            var ltSeedDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.LeaveType>().HasData(
                new ERP_Platform_API.Domain.Entities.HR.LeaveType { Id = 999, Name = "Congé annuel", AnnualAllowanceDays = 18, IsCarryForward = false, RequiresJustification = false, CreatedAt = ltSeedDate, UpdatedAt = ltSeedDate },
                new ERP_Platform_API.Domain.Entities.HR.LeaveType { Id = 2, Name = "Congé maladie", AnnualAllowanceDays = 30, IsCarryForward = false, RequiresJustification = true, CreatedAt = ltSeedDate, UpdatedAt = ltSeedDate },
                new ERP_Platform_API.Domain.Entities.HR.LeaveType { Id = 3, Name = "Congé exceptionnel", AnnualAllowanceDays = 7, IsCarryForward = false, RequiresJustification = true, CreatedAt = ltSeedDate, UpdatedAt = ltSeedDate },
                new ERP_Platform_API.Domain.Entities.HR.LeaveType { Id = 4, Name = "Congé maternité", AnnualAllowanceDays = 30, IsCarryForward = false, RequiresJustification = true, CreatedAt = ltSeedDate, UpdatedAt = ltSeedDate }
            );

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.AttendanceRecord>()
                .HasOne(a => a.User).WithMany(e => e.AttendanceRecords).HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.AttendanceRecord>()
                .HasIndex(a => new { a.UserId, a.Date }).IsUnique();

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.Payslip>()
                .HasOne(p => p.User).WithMany(e => e.Payslips).HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.Payslip>()
                .HasIndex(p => new { p.UserId, p.Month, p.Year }).IsUnique();

            foreach (var prop in new[] { nameof(ERP_Platform_API.Domain.Entities.HR.Payslip.BaseSalary), nameof(ERP_Platform_API.Domain.Entities.HR.Payslip.OvertimePay),
                nameof(ERP_Platform_API.Domain.Entities.HR.Payslip.AbsenceDeduction), nameof(ERP_Platform_API.Domain.Entities.HR.Payslip.CnssEmployee), nameof(ERP_Platform_API.Domain.Entities.HR.Payslip.CnssEmployer),
                nameof(ERP_Platform_API.Domain.Entities.HR.Payslip.IrppAmount), nameof(ERP_Platform_API.Domain.Entities.HR.Payslip.OtherDeductions), nameof(ERP_Platform_API.Domain.Entities.HR.Payslip.GrossSalary), nameof(ERP_Platform_API.Domain.Entities.HR.Payslip.NetSalary) })
            {
                modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.Payslip>().Property(prop).HasPrecision(18, 3);
            }

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.EvaluationForm>()
                .HasOne(f => f.Template).WithMany(t => t.EvaluationForms).HasForeignKey(f => f.TemplateId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.EvaluationForm>()
                .HasOne(f => f.User).WithMany(e => e.EvaluationForms).HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.EvaluationForm>()
                .HasOne(f => f.Evaluator).WithMany().HasForeignKey(f => f.EvaluatorId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.EvaluationForm>()
                .HasOne(f => f.HRValidator).WithMany().HasForeignKey(f => f.HRValidatorId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.EvaluationForm>()
                .HasIndex(f => new { f.UserId, f.EvaluationYear }).IsUnique();

            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.EvaluationForm>().Property(f => f.SelfEvalScore).HasPrecision(5, 2);
            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.EvaluationForm>().Property(f => f.ManagerScore).HasPrecision(5, 2);
            modelBuilder.Entity<ERP_Platform_API.Domain.Entities.HR.EvaluationForm>().Property(f => f.HRValidatedScore).HasPrecision(5, 2);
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
