using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HrPortal.Common.Dtos;
using HrPortal.Common.Models;
using HrPortal.DataAccess.Interfaces;
using HrPortal.Services.Logging;

namespace HrPortal.Api.Controllers;

/// <summary>Sistem loglarını görüntüleme. Loglar kişisel bilgi içerdiği için yalnızca Admin görebilir.</summary>
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class LogController : ApiControllerBase
{
    private readonly IAuditLogRepository _logs;
    private readonly IAuditLogger _audit;

    public LogController(IAuditLogRepository logs, IAuditLogger audit)
    {
        _logs = logs;
        _audit = audit;
    }

    // Tarayıcıdan gelen tarihleri UTC'ye çevirir (log zamanları UTC saklanır).
    private static DateTime? ToUtc(DateTime? d) => d == null ? null
        : d.Value.Kind == DateTimeKind.Local ? d.Value.ToUniversalTime()
        : DateTime.SpecifyKind(d.Value, DateTimeKind.Utc);

    private static AuditLogFilter BuildFilter(string? level, string? action, string? entity, int? userId, string? q,
        DateTime? fromDate, DateTime? toDate) =>
        new(ToUtc(fromDate), ToUtc(toDate), level, action, entity, userId, q);

    private static AuditLogDto ToDto(AuditLog l) => new(l.Id, DateTime.SpecifyKind(l.Timestamp, DateTimeKind.Utc),
        l.Level, l.UserId, l.UserName, l.Action, l.Entity, l.EntityId, l.Details, l.IpAddress);

    // GET api/log?page=1&pageSize=50&level=Warning&action=Delete&entity=Employee&q=elif&from=...&to=...
    [HttpGet]
    public async Task<IActionResult> GetPage([FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        [FromQuery] string? level = null, [FromQuery(Name = "action")] string? logAction = null,
        [FromQuery] string? entity = null, [FromQuery] int? userId = null, [FromQuery] string? q = null,
        [FromQuery(Name = "from")] DateTime? fromDate = null, [FromQuery(Name = "to")] DateTime? toDate = null)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 200) pageSize = 50;

        var (items, total) = await _logs.GetPageAsync(BuildFilter(level, logAction, entity, userId, q, fromDate, toDate), page, pageSize);
        return Ok(new PagedResult<AuditLogDto>(items.Select(ToDto).ToList(), total, page, pageSize));
    }

    // GET api/log/meta -> filtre listeleri için mevcut işlem ve varlık adları
    [HttpGet("meta")]
    public async Task<IActionResult> Meta() =>
        Ok(new LogMetaDto(await _logs.GetActionsAsync(), await _logs.GetEntitiesAsync(), LogLevels.All));

    // GET api/log/export -> filtreye uyan son 5000 kayıt CSV
    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] string? level = null, [FromQuery(Name = "action")] string? logAction = null,
        [FromQuery] string? entity = null, [FromQuery] int? userId = null, [FromQuery] string? q = null,
        [FromQuery(Name = "from")] DateTime? fromDate = null, [FromQuery(Name = "to")] DateTime? toDate = null)
    {
        var list = await _logs.GetFilteredAsync(BuildFilter(level, logAction, entity, userId, q, fromDate, toDate));
        var tr = new CultureInfo("tr-TR");
        static string Clean(string? s) => (s ?? "").Replace(';', ',').Replace('\r', ' ').Replace('\n', ' ');

        var sb = new StringBuilder();
        sb.AppendLine("Zaman (UTC);Seviye;Kullanıcı;İşlem;Varlık;Kayıt No;Detay;IP");
        foreach (var l in list)
        {
            sb.AppendLine(string.Join(';', l.Timestamp.ToString("dd.MM.yyyy HH:mm:ss", tr), l.Level, Clean(l.UserName),
                l.Action, l.Entity, Clean(l.EntityId), Clean(l.Details), Clean(l.IpAddress)));
        }

        await _audit.LogAsync(LogActions.Export, LogEntities.Log, null, $"Log kayıtları CSV olarak indirildi ({list.Count} kayıt)");
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "loglar.csv");
    }
}
