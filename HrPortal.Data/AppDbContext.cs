using Microsoft.EntityFrameworkCore;
using HrPortal.Common.Models;

namespace HrPortal.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<JobTitle> JobTitles => Set<JobTitle>();
    public DbSet<LeaveType> LeaveTypes => Set<LeaveType>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<OvertimeRecord> OvertimeRecords => Set<OvertimeRecord>();
    public DbSet<SalesRecord> SalesRecords => Set<SalesRecord>();
    public DbSet<TaskBonus> TaskBonuses => Set<TaskBonus>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Employee>().HasIndex(e => e.Email).IsUnique();
        b.Entity<Department>().HasIndex(d => d.Name).IsUnique();
        b.Entity<Employee>().Property(e => e.Salary).HasPrecision(18, 2);

        // Silme kazalarını önlemek için: kullanımdaki departman/ünvan/izin türü silinemesin.
        // Çalışan silinirken bağlı kayıtları EmployeeRepository.DeleteWithRecordsAsync açıkça siler.
        b.Entity<Employee>().HasOne(e => e.Department).WithMany()
            .HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Employee>().HasOne(e => e.JobTitle).WithMany()
            .HasForeignKey(e => e.JobTitleId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<LeaveRequest>().HasOne(l => l.Employee).WithMany()
            .HasForeignKey(l => l.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<LeaveRequest>().HasOne(l => l.LeaveType).WithMany()
            .HasForeignKey(l => l.LeaveTypeId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Announcement>().HasOne(a => a.Author).WithMany()
            .HasForeignKey(a => a.AuthorId).OnDelete(DeleteBehavior.Restrict);

        // ---- Ek ödemeler ----
        b.Entity<OvertimeRecord>(o =>
        {
            o.Property(x => x.Hours).HasPrecision(8, 2);
            o.Property(x => x.Multiplier).HasPrecision(5, 2);
            o.Property(x => x.HourlyRate).HasPrecision(18, 2);
            o.Property(x => x.Pay).HasPrecision(18, 2);
            o.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            o.HasIndex(x => new { x.EmployeeId, x.WorkDate });
        });
        b.Entity<SalesRecord>(s =>
        {
            s.Property(x => x.Amount).HasPrecision(18, 2);
            s.Property(x => x.CommissionRate).HasPrecision(6, 4);
            s.Property(x => x.Commission).HasPrecision(18, 2);
            s.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            s.HasIndex(x => new { x.EmployeeId, x.SaleDate });
        });
        b.Entity<TaskBonus>(t =>
        {
            t.Property(x => x.Amount).HasPrecision(18, 2);
            t.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            t.HasIndex(x => new { x.EmployeeId, x.CompletedDate });
        });

        // ---- Log ---- (Employee'ye FK yok: çalışan silinse de log kalır)
        b.Entity<AuditLog>().HasIndex(l => l.Timestamp);
    }
}
