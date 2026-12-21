using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HrPortal.Common.Dtos;
using HrPortal.Common.Models;
using HrPortal.DataAccess.Interfaces;
using HrPortal.Services;
using HrPortal.Services.Logging;
using HrPortal.Services.Providers;

namespace HrPortal.Api.Controllers;

[Route("api/[controller]")]
public class LeaveController : ApiControllerBase
{
    private readonly ILeaveRequestRepository _leaves;
    private readonly IEmployeeRepository _employees;
    private readonly ILeaveTypeRepository _types;
    private readonly LeaveService _service;
    private readonly IHolidayProvider _holidays;
    private readonly IAuditLogger _audit;

    public LeaveController(ILeaveRequestRepository leaves, IEmployeeRepository employees,
        ILeaveTypeRepository types, LeaveService service, IHolidayProvider holidays, IAuditLogger audit)
    {
        _leaves = leaves;
        _employees = employees;
        _types = types;
        _service = service;
        _holidays = holidays;
        _audit = audit;
    }

    private async Task<List<LeaveDto>> ToDtosAsync(List<LeaveRequest> list)
    {
        var reviewerIds = list.Where(l => l.ReviewedById.HasValue).Select(l => l.ReviewedById!.Value).Distinct().ToList();
        var names = reviewerIds.Count > 0 ? await _employees.GetNamesAsync(reviewerIds) : new Dictionary<int, string>();

        string? Reviewer(int? id) => id.HasValue && names.TryGetValue(id.Value, out var n) ? n : null;

        return list.OrderByDescending(l => l.CreatedAt).Select(l => new LeaveDto(
            l.Id, l.EmployeeId, l.Employee!.FullName, l.Employee.Department?.Name ?? "",
            l.LeaveTypeId, l.LeaveType!.Name, l.StartDate, l.EndDate, l.Days, l.Reason, l.Status,
            l.CreatedAt, Reviewer(l.ReviewedById), l.ReviewedAt, l.ReviewNote)).ToList();
    }

    // GET api/leave/balance -> benim yıllık izin bakiyem
    [HttpGet("balance")]
    public async Task<IActionResult> Balance()
    {
        var emp = await _employees.GetByIdAsync(CurrentUserId);
        return emp == null ? NotFound() : Ok(await _service.GetBalanceAsync(emp));
    }

    // GET api/leave/calculate?start=2026-03-02&end=2026-03-06 -> iş günü sayısı (resmi tatil web servisi dahil)
    [HttpGet("calculate")]
    public async Task<IActionResult> Calculate([FromQuery] DateTime start, [FromQuery] DateTime end)
    {
        if (end.Date < start.Date) return Ok(new { days = 0, holidays = new List<HolidayDto>() });

        var days = await _service.CountDaysAsync(start, end);
        var inRange = new List<HolidayDto>();
        for (int y = start.Year; y <= end.Year; y++)
            inRange.AddRange((await _holidays.GetHolidaysAsync(y))
                .Where(h => h.Date >= start.Date && h.Date <= end.Date));
        return Ok(new { days, holidays = inRange });
    }

    [HttpGet("mine")]
    public async Task<IActionResult> Mine()
    {
        var list = await _leaves.GetByEmployeeWithDetailsAsync(CurrentUserId);
        return Ok(await ToDtosAsync(list));
    }

    // GET api/leave?status=Pending  -> İK: tüm talepler
    [HttpGet]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> GetAll([FromQuery] LeaveStatus? status) =>
        Ok(await ToDtosAsync(await _leaves.GetAllWithDetailsAsync(status)));

    // GET api/leave/onleave?date=2026-03-04 -> o gün izinde olanlar
    [HttpGet("onleave")]
    public async Task<IActionResult> OnLeave([FromQuery] DateTime? date) =>
        Ok(await _service.GetOnLeaveAsync(date ?? DateTime.Today));

    // GET api/leave/calendar?year=2026&month=12 -> o ay onaylı izinde olanlar (herkes görebilir)
    [HttpGet("calendar")]
    public async Task<IActionResult> Calendar([FromQuery] int year, [FromQuery] int month)
    {
        if (month < 1 || month > 12 || year < 2000 || year > 2100)
            return BadRequest(new { message = "Geçersiz yıl veya ay." });

        var from = new DateTime(year, month, 1);
        return Ok(await _service.GetCalendarAsync(from, from.AddMonths(1).AddDays(-1)));
    }

    // Çalışan izin talebi oluşturur (kütüphane projesindeki "kullanıcı kitabı sepete ekler" akışı).
    [HttpPost]
    public async Task<IActionResult> Create(LeaveCreateRequest r)
    {
        var emp = await _employees.GetByIdAsync(CurrentUserId);
        if (emp == null) return NotFound();

        var start = r.StartDate.Date;
        var end = r.EndDate.Date;
        if (end < start) return BadRequest(new { message = "Bitiş tarihi başlangıçtan önce olamaz." });

        var type = await _types.GetByIdAsync(r.LeaveTypeId);
        if (type == null) return BadRequest(new { message = "İzin türü bulunamadı." });

        var days = await _service.CountDaysAsync(start, end);
        if (days <= 0) return BadRequest(new { message = "Seçilen aralıkta iş günü yok (hafta sonu / resmi tatil)." });

        var existing = await _leaves.GetOpenByEmployeeAsync(emp.Id);
        if (existing.Any(l => start <= l.EndDate.Date && end >= l.StartDate.Date))
            return Conflict(new { message = "Bu tarihlerde zaten bekleyen veya onaylı bir izniniz var." });

        if (type.CountsAgainstBalance)
        {
            var balance = await _service.GetBalanceAsync(emp, start.Year);
            if (days > balance.Remaining)
                return BadRequest(new { message = $"Yetersiz izin bakiyesi: {days} gün istediniz, kalan {balance.Remaining} gün." });
        }

        var created = await _leaves.InsertAsync(new LeaveRequest
        {
            EmployeeId = emp.Id,
            LeaveTypeId = type.Id,
            StartDate = start,
            EndDate = end,
            Days = days,
            Reason = r.Reason?.Trim()
        });
        await _audit.LogAsync(LogActions.Create, LogEntities.Leave, created.Id.ToString(),
            $"İzin talebi: {type.Name}, {start:dd.MM.yyyy} - {end:dd.MM.yyyy} ({days} iş günü)");
        return Ok(new { created.Id, created.Days });
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        var l = await _leaves.GetByIdAsync(id);
        if (l == null || l.EmployeeId != CurrentUserId) return NotFound();

        var canCancel = l.Status == LeaveStatus.Pending ||
                        (l.Status == LeaveStatus.Approved && l.StartDate.Date > DateTime.Today);
        if (!canCancel) return BadRequest(new { message = "Bu talep iptal edilemez." });

        var previous = l.Status;
        l.Status = LeaveStatus.Cancelled;
        await _leaves.UpdateAsync(l);
        await _audit.LogAsync(LogActions.Cancel, LogEntities.Leave, id.ToString(),
            $"İzin talebi iptal edildi ({l.StartDate:dd.MM.yyyy} - {l.EndDate:dd.MM.yyyy}, önceki durum: {previous})");
        return NoContent();
    }

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = "Admin,HR")]
    public Task<IActionResult> Approve(int id, LeaveReviewRequest? r) => ReviewAsync(id, LeaveStatus.Approved, r);

    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = "Admin,HR")]
    public Task<IActionResult> Reject(int id, LeaveReviewRequest? r) => ReviewAsync(id, LeaveStatus.Rejected, r);

    private async Task<IActionResult> ReviewAsync(int id, LeaveStatus newStatus, LeaveReviewRequest? r)
    {
        var l = await _leaves.GetByIdAsync(id);
        if (l == null) return NotFound();
        if (l.EmployeeId == CurrentUserId)
            return BadRequest(new { message = "Kendi izin talebinizi onaylayamaz veya reddedemezsiniz." });
        if (l.Status != LeaveStatus.Pending)
            return BadRequest(new { message = "Yalnızca beklemedeki talepler değerlendirilebilir." });

        l.Status = newStatus;
        l.ReviewedById = CurrentUserId;
        l.ReviewedAt = DateTime.UtcNow;
        l.ReviewNote = r?.Note?.Trim();
        await _leaves.UpdateAsync(l);

        var owner = (await _employees.GetNamesAsync(new[] { l.EmployeeId })).GetValueOrDefault(l.EmployeeId, "?");
        var note = string.IsNullOrWhiteSpace(l.ReviewNote) ? "" : $", not: {l.ReviewNote}";
        await _audit.LogAsync(newStatus == LeaveStatus.Approved ? LogActions.Approve : LogActions.Reject, LogEntities.Leave,
            id.ToString(), $"{owner} - {l.StartDate:dd.MM.yyyy} / {l.EndDate:dd.MM.yyyy} ({l.Days} gün){note}");
        return NoContent();
    }

    // GET api/leave/export -> CSV izin raporu
    [HttpGet("export")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Export()
    {
        var list = await ToDtosAsync(await _leaves.GetAllWithDetailsAsync());
        var tr = new CultureInfo("tr-TR");
        static string Clean(string? s) => (s ?? "").Replace(';', ',');

        var sb = new StringBuilder();
        sb.AppendLine("Çalışan;Departman;İzin Türü;Başlangıç;Bitiş;İş Günü;Durum;Gerekçe;Değerlendiren;Not");
        foreach (var l in list)
        {
            sb.AppendLine(string.Join(';', Clean(l.EmployeeName), Clean(l.Department), Clean(l.LeaveType),
                l.StartDate.ToString("dd.MM.yyyy", tr), l.EndDate.ToString("dd.MM.yyyy", tr), l.Days,
                l.Status, Clean(l.Reason), Clean(l.ReviewedBy), Clean(l.ReviewNote)));
        }

        await _audit.LogAsync(LogActions.Export, LogEntities.Leave, null, $"İzin raporu CSV olarak indirildi ({list.Count} kayıt)");
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "izinler.csv");
    }
}
