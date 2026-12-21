using HrPortal.Common.Models;
using HrPortal.Data;
using HrPortal.Services;
using HrPortal.Services.Payroll;

namespace HrPortal.Api.Security;

/// <summary>İlk çalıştırmada boş veritabanına örnek veri ekler.</summary>
public static class DbSeeder
{
    public static void Seed(AppDbContext db)
    {
        if (db.Employees.Any()) return;
        var today = DateTime.Today;

        // ---- Departmanlar, ünvanlar, izin türleri ----
        var hrDept = new Department { Name = "İnsan Kaynakları", Description = "İşe alım, özlük, izin yönetimi" };
        var itDept = new Department { Name = "Yazılım", Description = "Ürün geliştirme" };
        var salesDept = new Department { Name = "Satış", Description = "Müşteri ve satış operasyonları" };
        var finDept = new Department { Name = "Finans", Description = "Muhasebe ve bütçe" };
        var opsDept = new Department { Name = "Operasyon", Description = "Günlük operasyon süreçleri" };
        db.Departments.AddRange(hrDept, itDept, salesDept, finDept, opsDept);

        var tSysAdmin = new JobTitle { Title = "Sistem Yöneticisi" };
        var tHr = new JobTitle { Title = "İK Uzmanı" };
        var tDev = new JobTitle { Title = "Yazılım Geliştirici" };
        var tSenior = new JobTitle { Title = "Kıdemli Yazılım Geliştirici" };
        var tSales = new JobTitle { Title = "Satış Temsilcisi" };
        var tAcc = new JobTitle { Title = "Muhasebe Uzmanı" };
        var tOps = new JobTitle { Title = "Operasyon Uzmanı" };
        db.JobTitles.AddRange(tSysAdmin, tHr, tDev, tSenior, tSales, tAcc, tOps);

        var annual = new LeaveType { Name = "Yıllık İzin", CountsAgainstBalance = true };
        var sick = new LeaveType { Name = "Hastalık İzni", CountsAgainstBalance = false };
        var excuse = new LeaveType { Name = "Mazeret İzni", CountsAgainstBalance = false };
        var unpaid = new LeaveType { Name = "Ücretsiz İzin", CountsAgainstBalance = false };
        db.LeaveTypes.AddRange(annual, sick, excuse, unpaid);
        db.SaveChanges();

        // ---- Çalışanlar (her biri aynı zamanda giriş hesabı) ----
        var adminHash = BCrypt.Net.BCrypt.HashPassword("Admin123!");
        var hrHash = BCrypt.Net.BCrypt.HashPassword("Ik123!");
        var demoHash = BCrypt.Net.BCrypt.HashPassword("Demo123!");
        var empHash = BCrypt.Net.BCrypt.HashPassword("Calisan123!");

        var admin = new Employee { FullName = "Sistem Yöneticisi", Email = "admin@admin.com", PasswordHash = adminHash, Role = Roles.Admin, DepartmentId = hrDept.Id, JobTitleId = tSysAdmin.Id, HireDate = today.AddYears(-5), Salary = 85000m, AnnualLeaveDays = 20, Phone = "0532 000 00 01" };
        var hr = new Employee { FullName = "Elif Kaya", Email = "ik@sirket.com", PasswordHash = hrHash, Role = Roles.HR, DepartmentId = hrDept.Id, JobTitleId = tHr.Id, HireDate = today.AddYears(-3), Salary = 62000m, AnnualLeaveDays = 18, Phone = "0532 000 00 02" };
        var demo = new Employee { FullName = "Demo Çalışan", Email = "demo@demo.com", PasswordHash = demoHash, Role = Roles.Employee, DepartmentId = itDept.Id, JobTitleId = tDev.Id, HireDate = today.AddYears(-2), Salary = 70000m, AnnualLeaveDays = 14, Phone = "0532 000 00 03" };
        var mert = new Employee { FullName = "Mert Yılmaz", Email = "mert@sirket.com", PasswordHash = empHash, Role = Roles.Employee, DepartmentId = itDept.Id, JobTitleId = tSenior.Id, HireDate = today.AddYears(-6), Salary = 110000m, AnnualLeaveDays = 20 };
        var zeynep = new Employee { FullName = "Zeynep Demir", Email = "zeynep@sirket.com", PasswordHash = empHash, Role = Roles.Employee, DepartmentId = salesDept.Id, JobTitleId = tSales.Id, HireDate = today.AddYears(-1), Salary = 55000m, AnnualLeaveDays = 14 };
        var can = new Employee { FullName = "Can Öztürk", Email = "can@sirket.com", PasswordHash = empHash, Role = Roles.Employee, DepartmentId = finDept.Id, JobTitleId = tAcc.Id, HireDate = today.AddYears(-4), Salary = 64000m, AnnualLeaveDays = 18 };
        var selin = new Employee { FullName = "Selin Arslan", Email = "selin@sirket.com", PasswordHash = empHash, Role = Roles.Employee, DepartmentId = opsDept.Id, JobTitleId = tOps.Id, HireDate = today.AddDays(-30), Salary = 48000m, AnnualLeaveDays = 14 };
        db.Employees.AddRange(admin, hr, demo, mert, zeynep, can, selin);
        db.SaveChanges();

        // ---- Örnek izin talepleri ----
        var none = new HashSet<DateTime>();
        LeaveRequest Make(Employee e, LeaveType t, DateTime start, DateTime end, LeaveStatus status, string? reason, string? note = null) => new()
        {
            EmployeeId = e.Id, LeaveTypeId = t.Id, StartDate = start.Date, EndDate = end.Date,
            Days = Math.Max(1, LeaveCalculator.CountWorkingDays(start, end, none)),
            Status = status, Reason = reason,
            ReviewedById = status == LeaveStatus.Pending ? null : hr.Id,
            ReviewedAt = status == LeaveStatus.Pending ? null : DateTime.UtcNow.AddDays(-1),
            ReviewNote = note
        };

        db.LeaveRequests.AddRange(
            Make(demo, annual, today.AddDays(-40), today.AddDays(-36), LeaveStatus.Approved, "Aile ziyareti"),
            Make(demo, annual, today.AddDays(14), today.AddDays(16), LeaveStatus.Pending, "Kısa tatil"),
            Make(mert, annual, today.AddDays(-1), today.AddDays(2), LeaveStatus.Approved, "Tatil"),
            Make(zeynep, excuse, today.AddDays(7), today.AddDays(7), LeaveStatus.Pending, "Resmi işlem"),
            Make(can, annual, today.AddDays(20), today.AddDays(30), LeaveStatus.Rejected, "Yaz tatili", "Dönem kapanışı nedeniyle uygun değil."),
            Make(can, annual, today.AddDays(3), today.AddDays(6), LeaveStatus.Approved, "Kısa tatil"),
            Make(selin, excuse, today.AddDays(9), today.AddDays(10), LeaveStatus.Approved, "Taşınma"));

        // ---- Duyurular ----
        db.Announcements.AddRange(
            new Announcement { Title = "Yıl sonu performans görüşmeleri", Body = "Görüşmeler önümüzdeki hafta başlıyor. Takvim davetlerini kontrol edin.", AuthorId = hr.Id, CreatedAt = DateTime.UtcNow.AddDays(-2) },
            new Announcement { Title = "Yeni izin sistemi yayında", Body = "Artık izin taleplerinizi bu portal üzerinden oluşturabilir ve durumunu takip edebilirsiniz.", AuthorId = admin.Id, CreatedAt = DateTime.UtcNow.AddDays(-5) });
        db.SaveChanges();

        // ---- Örnek ek ödemeler (fazla mesai, satış primi, görev primi) ----
        // Oranlar appsettings.json -> "Payroll" ile aynıdır: saatlik ücret = maaş/225, hafta içi x1.5, pazar x2, satış primi %2.
        DateTime Day(int day) => new DateTime(today.Year, today.Month, Math.Min(day, today.Day));
        var lastMonth = today.AddMonths(-1);

        OvertimeRecord Overtime(Employee e, DateTime d, decimal hours, string note)
        {
            var mult = d.DayOfWeek == DayOfWeek.Sunday ? 2.0m : 1.5m;
            var rate = PayrollCalculator.HourlyRate(e.Salary, 225m);
            return new OvertimeRecord
            {
                EmployeeId = e.Id, WorkDate = d.Date, Hours = hours, Multiplier = mult, HourlyRate = rate,
                Pay = PayrollCalculator.OvertimePay(rate, hours, mult), Note = note, CreatedById = hr.Id
            };
        }
        SalesRecord Sale(Employee e, DateTime d, decimal amount, string customer) => new()
        {
            EmployeeId = e.Id, SaleDate = d.Date, Amount = amount, CommissionRate = 0.02m,
            Commission = PayrollCalculator.Commission(amount, 0.02m), Customer = customer, CreatedById = hr.Id
        };
        TaskBonus Bonus(Employee e, DateTime d, string title, decimal amount, string? note) => new()
        {
            EmployeeId = e.Id, Title = title, CompletedDate = d.Date, Amount = amount, Note = note, CreatedById = hr.Id
        };

        db.OvertimeRecords.AddRange(
            Overtime(demo, Day(2), 3m, "Sürüm çıkışı"),
            Overtime(demo, Day(5), 2.5m, "Hata düzeltme"),
            Overtime(mert, Day(3), 4m, "Üretim sorunu"),
            Overtime(can, Day(4), 2m, "Dönem kapanışı"),
            Overtime(selin, new DateTime(lastMonth.Year, lastMonth.Month, 15), 3m, "Sayım"));

        db.SalesRecords.AddRange(
            Sale(zeynep, Day(1), 120000m, "Akın Ltd."),
            Sale(zeynep, Day(3), 85000m, "Birlik A.Ş."),
            Sale(zeynep, Day(5), 42500m, "Yıldız Market"),
            Sale(zeynep, new DateTime(lastMonth.Year, lastMonth.Month, 20), 150000m, "Deniz Lojistik"));

        db.TaskBonuses.AddRange(
            Bonus(mert, Day(2), "Kritik güvenlik açığının kapatılması", 5000m, "Hafta sonu müdahalesi"),
            Bonus(can, Day(4), "Yıl sonu denetim hazırlığı", 3000m, null),
            Bonus(demo, Day(3), "Yeni müşteri portalı teslimi", 2500m, null));
        db.SaveChanges();

        // ---- İlk log kaydı ----
        db.AuditLogs.Add(new AuditLog
        {
            Level = LogLevels.Info, UserName = "Sistem", Action = LogActions.Create, Entity = LogEntities.System,
            Details = "Veritabanı oluşturuldu ve örnek veri yüklendi."
        });
        db.SaveChanges();
    }
}
