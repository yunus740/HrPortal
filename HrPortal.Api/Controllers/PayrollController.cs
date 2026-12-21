using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HrPortal.Common.Dtos;
using HrPortal.Common.Models;
using HrPortal.DataAccess.Interfaces;
using HrPortal.Services.Logging;
using HrPortal.Services.Payroll;

namespace HrPortal.Api.Controllers;

/// <summary>
/// Ek ödemeler: fazla mesai, satış primi ve önemli görev primi.
/// Kayıtları İK/Admin girer; çalışan yalnızca kendi bordro özetini görür.
/// </summary>
[Route("api/[controller]")]
public class PayrollController : ApiControllerBase
{
    private readonly PayrollService _payroll;
    private readonly IEmployeeRepository _employees;
    private readonly IOvertimeRepository _overtime;
    private readonly ISalesRepository _sales;
    private readonly ITaskBonusRepository _tasks;
    private readonly IAuditLogger _audit;

    public PayrollController(PayrollService payroll, IEmployeeRepository employees, IOvertimeRepository overtime,
        ISalesRepository sales, ITaskBonusRepository tasks, IAuditLogger audit)
    {
        _payroll = payroll;
        _employees = employees;
        _overtime = overtime;
        _sales = sales;
        _tasks = tasks;
        _audit = audit;
    }

    private static bool ValidPeriod(int y, int m) => y >= 2000 && y <= 2100 && m >= 1 && m <= 12;

    private static (int Year, int Month) Resolve(int? year, int? month)
    {
        var t = DateTime.Today;
        return (year ?? t.Year, month ?? t.Month);
    }

    // Kayıt girilecek çalışanı doğrular. Kimse kendi adına kayıt giremez (izin onayındaki kuralın aynısı).
    private async Task<(Employee? Employee, IActionResult? Error)> ResolveTargetAsync(int employeeId)
    {
        if (employeeId == CurrentUserId)
            return (null, BadRequest(new { message = "Kendi adınıza ek ödeme kaydı giremezsiniz." }));
        var emp = await _employees.GetByIdAsync(employeeId);
        if (emp == null || !emp.IsActive)
            return (null, BadRequest(new { message = "Aktif çalışan bulunamadı." }));
        return (emp, null);
    }

    // GET api/payroll/options -> oranlar (arayüzde açıklama için)
    [HttpGet("options")]
    public IActionResult Options()
    {
        var o = _payroll.Options;
        return Ok(new PayrollOptionsDto(o.MonthlyWorkHours, o.OvertimeMultiplier, o.HolidayOvertimeMultiplier,
            o.SalesCommissionRate, o.MaxOvertimeHoursPerDay));
    }

    // GET api/payroll/mine?year=2026&month=12 -> benim bordro özetim ve kayıtlarım
    [HttpGet("mine")]
    public async Task<IActionResult> Mine([FromQuery] int? year, [FromQuery] int? month)
    {
        var (y, m) = Resolve(year, month);
        if (!ValidPeriod(y, m)) return BadRequest(new { message = "Geçersiz dönem." });
        var d = await _payroll.GetDetailAsync(CurrentUserId, y, m);
        return d == null ? NotFound() : Ok(d);
    }

    // GET api/payroll?year=2026&month=12 -> İK: tüm aktif çalışanların özeti
    [HttpGet]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> GetAll([FromQuery] int? year, [FromQuery] int? month)
    {
        var (y, m) = Resolve(year, month);
        if (!ValidPeriod(y, m)) return BadRequest(new { message = "Geçersiz dönem." });
        return Ok(await _payroll.GetAllSummariesAsync(y, m));
    }

    // GET api/payroll/employee/5?year=2026&month=12 -> İK: bir çalışanın özeti ve kayıtları
    [HttpGet("employee/{id:int}")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> ForEmployee(int id, [FromQuery] int? year, [FromQuery] int? month)
    {
        var (y, m) = Resolve(year, month);
        if (!ValidPeriod(y, m)) return BadRequest(new { message = "Geçersiz dönem." });
        var d = await _payroll.GetDetailAsync(id, y, m);
        return d == null ? NotFound() : Ok(d);
    }

    // ---------------- Fazla mesai ----------------

    [HttpPost("overtime")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> AddOvertime(OvertimeCreateRequest r)
    {
        var (emp, error) = await ResolveTargetAsync(r.EmployeeId);
        if (error != null) return error;

        var date = r.WorkDate.Date;
        var hours = Math.Round(r.Hours, 2);
        if (date > DateTime.Today) return BadRequest(new { message = "Gelecek tarihli fazla mesai girilemez." });
        if (hours <= 0) return BadRequest(new { message = "Fazla mesai süresi 0'dan büyük olmalı." });

        var max = _payroll.Options.MaxOvertimeHoursPerDay;
        var already = await _payroll.GetOvertimeHoursOnDayAsync(emp!.Id, date);
        if (already + hours > max)
            return BadRequest(new { message = $"Bir günde en fazla {max} saat fazla mesai girilebilir (o gün için girilmiş: {already} saat)." });

        var rec = await _payroll.AddOvertimeAsync(emp, date, hours, r.Note, CurrentUserId);
        await _audit.LogAsync(LogActions.Create, LogEntities.Overtime, rec.Id.ToString(),
            $"{emp.FullName}: {date:dd.MM.yyyy}, {hours} saat x{rec.Multiplier} = {rec.Pay:N2} TL");
        return Ok(new { rec.Id, rec.Pay });
    }

    [HttpDelete("overtime/{id:int}")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> DeleteOvertime(int id)
    {
        var rec = await _overtime.GetByIdAsync(id);
        if (rec == null) return NotFound();
        if (rec.EmployeeId == CurrentUserId) return BadRequest(new { message = "Kendi ek ödeme kaydınızı silemezsiniz." });

        var who = (await _employees.GetNamesAsync(new[] { rec.EmployeeId })).GetValueOrDefault(rec.EmployeeId, "?");
        var details = $"{who}: {rec.WorkDate:dd.MM.yyyy}, {rec.Hours} saat = {rec.Pay:N2} TL";
        await _overtime.DeleteAsync(id);
        await _audit.LogAsync(LogActions.Delete, LogEntities.Overtime, id.ToString(), "Fazla mesai kaydı silindi - " + details, LogLevels.Warning);
        return NoContent();
    }

    // ---------------- Satış primi ----------------

    [HttpPost("sales")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> AddSale(SalesCreateRequest r)
    {
        var (emp, error) = await ResolveTargetAsync(r.EmployeeId);
        if (error != null) return error;

        var date = r.SaleDate.Date;
        var amount = Math.Round(r.Amount, 2);
        if (date > DateTime.Today) return BadRequest(new { message = "Gelecek tarihli satış girilemez." });
        if (amount <= 0) return BadRequest(new { message = "Satış tutarı 0'dan büyük olmalı." });

        var rec = await _payroll.AddSaleAsync(emp!, date, amount, r.Customer, CurrentUserId);
        await _audit.LogAsync(LogActions.Create, LogEntities.Sales, rec.Id.ToString(),
            $"{emp!.FullName}: {date:dd.MM.yyyy}, satış {amount:N2} TL, prim %{rec.CommissionRate * 100:0.##} = {rec.Commission:N2} TL");
        return Ok(new { rec.Id, rec.Commission });
    }

    [HttpDelete("sales/{id:int}")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> DeleteSale(int id)
    {
        var rec = await _sales.GetByIdAsync(id);
        if (rec == null) return NotFound();
        if (rec.EmployeeId == CurrentUserId) return BadRequest(new { message = "Kendi ek ödeme kaydınızı silemezsiniz." });

        var who = (await _employees.GetNamesAsync(new[] { rec.EmployeeId })).GetValueOrDefault(rec.EmployeeId, "?");
        var details = $"{who}: {rec.SaleDate:dd.MM.yyyy}, satış {rec.Amount:N2} TL, prim {rec.Commission:N2} TL";
        await _sales.DeleteAsync(id);
        await _audit.LogAsync(LogActions.Delete, LogEntities.Sales, id.ToString(), "Satış kaydı silindi - " + details, LogLevels.Warning);
        return NoContent();
    }

    // ---------------- Önemli görev primi ----------------

    [HttpPost("tasks")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> AddTask(TaskBonusCreateRequest r)
    {
        var (emp, error) = await ResolveTargetAsync(r.EmployeeId);
        if (error != null) return error;

        var date = r.CompletedDate.Date;
        var amount = Math.Round(r.Amount, 2);
        if (string.IsNullOrWhiteSpace(r.Title)) return BadRequest(new { message = "Görev adı gerekli." });
        if (date > DateTime.Today) return BadRequest(new { message = "Gelecek tarihli görev girilemez." });
        if (amount <= 0) return BadRequest(new { message = "Prim tutarı 0'dan büyük olmalı." });

        var rec = await _payroll.AddTaskBonusAsync(emp!, r.Title, date, amount, r.Note, CurrentUserId);
        await _audit.LogAsync(LogActions.Create, LogEntities.TaskBonus, rec.Id.ToString(),
            $"{emp!.FullName}: {rec.Title}, {date:dd.MM.yyyy}, prim {amount:N2} TL");
        return Ok(new { rec.Id });
    }

    [HttpDelete("tasks/{id:int}")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> DeleteTask(int id)
    {
        var rec = await _tasks.GetByIdAsync(id);
        if (rec == null) return NotFound();
        if (rec.EmployeeId == CurrentUserId) return BadRequest(new { message = "Kendi ek ödeme kaydınızı silemezsiniz." });

        var who = (await _employees.GetNamesAsync(new[] { rec.EmployeeId })).GetValueOrDefault(rec.EmployeeId, "?");
        var details = $"{who}: {rec.Title}, {rec.CompletedDate:dd.MM.yyyy}, prim {rec.Amount:N2} TL";
        await _tasks.DeleteAsync(id);
        await _audit.LogAsync(LogActions.Delete, LogEntities.TaskBonus, id.ToString(), "Görev primi silindi - " + details, LogLevels.Warning);
        return NoContent();
    }

    // GET api/payroll/export?year=2026&month=12 -> CSV bordro raporu
    [HttpGet("export")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Export([FromQuery] int? year, [FromQuery] int? month)
    {
        var (y, m) = Resolve(year, month);
        if (!ValidPeriod(y, m)) return BadRequest(new { message = "Geçersiz dönem." });

        var list = await _payroll.GetAllSummariesAsync(y, m);
        var tr = new CultureInfo("tr-TR");
        static string Clean(string? s) => (s ?? "").Replace(';', ',');
        string N(decimal v) => v.ToString("0.00", tr);

        var sb = new StringBuilder();
        sb.AppendLine("Çalışan;Departman;Dönem;Temel Maaş;Mesai Saati;Mesai Ücreti;Satış Tutarı;Satış Primi;Görev Sayısı;Görev Primi;Ek Ödeme Toplamı;Toplam");
        foreach (var p in list)
        {
            sb.AppendLine(string.Join(';', Clean(p.EmployeeName), Clean(p.Department), $"{m:00}.{y}",
                N(p.BaseSalary), p.OvertimeHours.ToString("0.##", tr), N(p.OvertimePay), N(p.SalesTotal),
                N(p.SalesCommission), p.TaskCount, N(p.TaskBonus), N(p.ExtraTotal), N(p.TotalPay)));
        }

        await _audit.LogAsync(LogActions.Export, LogEntities.Payroll, null, $"{m:00}.{y} bordro raporu CSV olarak indirildi ({list.Count} çalışan)");
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"bordro-{y}-{m:00}.csv");
    }
}
