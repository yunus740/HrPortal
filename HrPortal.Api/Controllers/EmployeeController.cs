using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HrPortal.Common.Dtos;
using HrPortal.Common.Models;
using HrPortal.DataAccess.Interfaces;
using HrPortal.Services.Logging;

namespace HrPortal.Api.Controllers;

[Route("api/[controller]")]
public class EmployeeController : ApiControllerBase
{
    private readonly IEmployeeRepository _employees;
    private readonly IDepartmentRepository _departments;
    private readonly IJobTitleRepository _titles;
    private readonly IAuditLogger _audit;

    public EmployeeController(IEmployeeRepository employees, IDepartmentRepository departments,
        IJobTitleRepository titles, IAuditLogger audit)
    {
        _employees = employees;
        _departments = departments;
        _titles = titles;
        _audit = audit;
    }

    // GET api/employee?q=elif&departmentId=2  -> ada/e-postaya göre arama, departmana göre filtre
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? q, [FromQuery] int? departmentId)
    {
        // çalışanlar yalnızca aktif rehberi görür
        var list = await _employees.GetAllWithDetailsAsync(onlyActive: !IsHr, departmentId: departmentId);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var s = q.Trim();
            list = list.Where(e => e.FullName.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                                   e.Email.Contains(s, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        return Ok(list.Select(e => Mappers.ToDto(e, IsHr)));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var e = await _employees.GetByIdWithDetailsAsync(id);
        if (e == null) return NotFound();
        return Ok(Mappers.ToDto(e, IsHr || id == CurrentUserId));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Create(EmployeeSaveRequest r)
    {
        var error = await ValidateAsync(r, requirePassword: true);
        if (error != null) return BadRequest(new { message = error });

        var email = r.Email.Trim().ToLowerInvariant();
        if (await _employees.EmailExistsAsync(email))
            return Conflict(new { message = "Bu e-posta adresi zaten kayıtlı." });

        var emp = await _employees.InsertAsync(new Employee
        {
            FullName = r.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(r.Password!),
            Role = string.IsNullOrWhiteSpace(r.Role) ? Roles.Employee : r.Role,
            Phone = r.Phone?.Trim(),
            DepartmentId = r.DepartmentId,
            JobTitleId = r.JobTitleId,
            HireDate = r.HireDate.Date,
            Salary = r.Salary,
            AnnualLeaveDays = r.AnnualLeaveDays
        });
        await _audit.LogAsync(LogActions.Create, LogEntities.Employee, emp.Id.ToString(),
            $"Çalışan eklendi: {emp.FullName} ({emp.Email}), rol: {emp.Role}, maaş: {emp.Salary:N2} TL");
        return await GetById(emp.Id);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Update(int id, EmployeeSaveRequest r)
    {
        var error = await ValidateAsync(r, requirePassword: false);
        if (error != null) return BadRequest(new { message = error });

        var emp = await _employees.GetByIdAsync(id);
        if (emp == null) return NotFound();

        if (id == CurrentUserId && r.Salary != emp.Salary)
            return BadRequest(new { message = "Kendi maaşınızı değiştiremezsiniz." });

        var email = r.Email.Trim().ToLowerInvariant();
        if (await _employees.EmailExistsAsync(email, id))
            return Conflict(new { message = "Bu e-posta adresi başka bir çalışanda kayıtlı." });

        // Neyin değiştiğini log için topla (şifrenin kendisi asla loga yazılmaz).
        var changes = new List<string>();
        void Diff(string label, object? before, object? after)
        {
            if (!Equals(before, after)) changes.Add($"{label}: {before} → {after}");
        }
        var newName = r.FullName.Trim();
        var newPhone = r.Phone?.Trim();
        Diff("Ad", emp.FullName, newName);
        Diff("E-posta", emp.Email, email);
        Diff("Telefon", emp.Phone, newPhone);
        Diff("DepartmanId", emp.DepartmentId, r.DepartmentId);
        Diff("ÜnvanId", emp.JobTitleId, r.JobTitleId);
        Diff("İşe giriş", emp.HireDate.Date.ToString("dd.MM.yyyy"), r.HireDate.Date.ToString("dd.MM.yyyy"));
        Diff("Maaş", emp.Salary, r.Salary);
        Diff("Yıllık izin", emp.AnnualLeaveDays, r.AnnualLeaveDays);
        if (!string.IsNullOrWhiteSpace(r.Password)) changes.Add("Şifre değiştirildi");

        emp.FullName = newName;
        emp.Email = email;
        emp.Phone = newPhone;
        emp.DepartmentId = r.DepartmentId;
        emp.JobTitleId = r.JobTitleId;
        emp.HireDate = r.HireDate.Date;
        emp.Salary = r.Salary;
        emp.AnnualLeaveDays = r.AnnualLeaveDays;
        if (!string.IsNullOrWhiteSpace(r.Password)) emp.PasswordHash = BCrypt.Net.BCrypt.HashPassword(r.Password);
        await _employees.UpdateAsync(emp);

        await _audit.LogAsync(LogActions.Update, LogEntities.Employee, id.ToString(),
            changes.Count == 0 ? $"{emp.FullName}: değişiklik yok" : $"{emp.FullName}: " + string.Join("; ", changes));
        return await GetById(id);
    }

    // Rol değiştirme yalnızca Admin'e açıktır.
    [HttpPut("{id:int}/role")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SetRole(int id, [FromBody] string role)
    {
        if (!Roles.All.Contains(role)) return BadRequest(new { message = "Geçersiz rol." });
        if (id == CurrentUserId) return BadRequest(new { message = "Kendi rolünüzü değiştiremezsiniz." });

        var emp = await _employees.GetByIdAsync(id);
        if (emp == null) return NotFound();
        var oldRole = emp.Role;
        emp.Role = role;
        await _employees.UpdateAsync(emp);
        await _audit.LogAsync(LogActions.RoleChanged, LogEntities.Employee, id.ToString(),
            $"{emp.FullName}: rol {oldRole} → {role}", LogLevels.Warning);
        return await GetById(id);
    }

    // Maaş değiştirme: Admin ve İK. Kimse kendi maaşını değiştiremez (ek ödemelerdeki kuralın aynısı).
    [HttpPut("{id:int}/salary")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> SetSalary(int id, [FromBody] decimal salary)
    {
        if (salary <= 0) return BadRequest(new { message = "Maaş 0'dan büyük olmalı." });
        if (id == CurrentUserId) return BadRequest(new { message = "Kendi maaşınızı değiştiremezsiniz." });

        var emp = await _employees.GetByIdAsync(id);
        if (emp == null) return NotFound();
        var oldSalary = emp.Salary;
        emp.Salary = Math.Round(salary, 2);
        await _employees.UpdateAsync(emp);
        await _audit.LogAsync(LogActions.Update, LogEntities.Employee, id.ToString(),
            $"{emp.FullName}: maaş {oldSalary:N2} → {emp.Salary:N2} TL");
        return await GetById(id);
    }

    [HttpPut("{id:int}/toggle-active")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> ToggleActive(int id)
    {
        if (id == CurrentUserId) return BadRequest(new { message = "Kendi hesabınızı pasif yapamazsınız." });

        var emp = await _employees.GetByIdAsync(id);
        if (emp == null) return NotFound();
        emp.IsActive = !emp.IsActive;
        await _employees.UpdateAsync(emp);
        await _audit.LogAsync(LogActions.StatusChanged, LogEntities.Employee, id.ToString(),
            $"{emp.FullName}: hesap {(emp.IsActive ? "aktif" : "pasif")} yapıldı");
        return await GetById(id);
    }

    // Kalıcı silme (yalnızca Admin): çalışanın izin, ek ödeme ve duyuru kayıtları da silinir.
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        if (id == CurrentUserId) return BadRequest(new { message = "Kendi hesabınızı silemezsiniz." });

        var emp = await _employees.GetByIdAsync(id);
        if (emp == null) return NotFound();

        var name = emp.FullName;
        var mail = emp.Email;
        var removed = await _employees.DeleteWithRecordsAsync(id);
        if (removed == null) return NotFound();
        await _audit.LogAsync(LogActions.Delete, LogEntities.Employee, id.ToString(),
            $"Çalışan silindi: {name} ({mail}). Birlikte silinen kayıtlar: {removed.Leaves} izin, " +
            $"{removed.Overtime} mesai, {removed.Sales} satış, {removed.TaskBonuses} görev primi, {removed.Announcements} duyuru", LogLevels.Warning);
        return NoContent();
    }

    // GET api/employee/export -> Excel'de açılabilen CSV çalışan listesi
    [HttpGet("export")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Export()
    {
        var list = await _employees.GetAllWithDetailsAsync();
        var tr = new CultureInfo("tr-TR");
        static string Clean(string? s) => (s ?? "").Replace(';', ',');

        var sb = new StringBuilder();
        sb.AppendLine("Ad Soyad;E-posta;Telefon;Departman;Ünvan;İşe Giriş;Maaş;Yıllık İzin Hakkı;Rol;Durum");
        foreach (var e in list)
        {
            sb.AppendLine(string.Join(';', Clean(e.FullName), Clean(e.Email), Clean(e.Phone),
                Clean(e.Department?.Name), Clean(e.JobTitle?.Title), e.HireDate.ToString("dd.MM.yyyy", tr),
                e.Salary.ToString("0.00", tr), e.AnnualLeaveDays, e.Role, e.IsActive ? "Aktif" : "Pasif"));
        }

        await _audit.LogAsync(LogActions.Export, LogEntities.Employee, null, $"Çalışan listesi CSV olarak indirildi ({list.Count} kayıt)");
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "calisanlar.csv");
    }

    private async Task<string?> ValidateAsync(EmployeeSaveRequest r, bool requirePassword)
    {
        if (string.IsNullOrWhiteSpace(r.FullName)) return "Ad soyad gerekli.";
        if (string.IsNullOrWhiteSpace(r.Email) || !r.Email.Contains('@')) return "Geçerli bir e-posta gerekli.";
        if (requirePassword && (r.Password ?? "").Length < 6) return "Şifre en az 6 karakter olmalı.";
        if (!string.IsNullOrEmpty(r.Password) && r.Password.Length < 6) return "Şifre en az 6 karakter olmalı.";
        if (r.Salary < 0) return "Maaş negatif olamaz.";
        if (r.AnnualLeaveDays < 0 || r.AnnualLeaveDays > 60) return "Yıllık izin hakkı 0-60 gün arasında olmalı.";
        if (await _departments.GetByIdAsync(r.DepartmentId) == null) return "Departman bulunamadı.";
        if (await _titles.GetByIdAsync(r.JobTitleId) == null) return "Ünvan bulunamadı.";

        if (!string.IsNullOrWhiteSpace(r.Role))
        {
            if (!Roles.All.Contains(r.Role)) return "Geçersiz rol.";
            if (r.Role == Roles.Admin && !IsAdmin) return "Admin rolü yalnızca Admin tarafından verilebilir.";
        }
        return null;
    }
}
