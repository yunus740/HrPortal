using Microsoft.EntityFrameworkCore;
using HrPortal.Common.Models;
using HrPortal.Data;
using HrPortal.DataAccess.Interfaces;

namespace HrPortal.DataAccess.Concrete;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly AppDbContext _context;
    public AuditLogRepository(AppDbContext context) => _context = context;

    private IQueryable<AuditLog> Filtered(AuditLogFilter f)
    {
        var q = _context.AuditLogs.AsNoTracking().AsQueryable();
        if (f.From.HasValue) q = q.Where(l => l.Timestamp >= f.From.Value);
        if (f.To.HasValue) q = q.Where(l => l.Timestamp <= f.To.Value);
        if (!string.IsNullOrWhiteSpace(f.Level)) q = q.Where(l => l.Level == f.Level);
        if (!string.IsNullOrWhiteSpace(f.Action)) q = q.Where(l => l.Action == f.Action);
        if (!string.IsNullOrWhiteSpace(f.Entity)) q = q.Where(l => l.Entity == f.Entity);
        if (f.UserId.HasValue) q = q.Where(l => l.UserId == f.UserId.Value);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim();
            q = q.Where(l => l.UserName.Contains(s) || (l.Details != null && l.Details.Contains(s)) ||
                             (l.EntityId != null && l.EntityId.Contains(s)));
        }
        return q;
    }

    public async Task InsertAsync(AuditLog log)
    {
        await _context.AuditLogs.AddAsync(log);
        await _context.SaveChangesAsync();
    }

    public async Task<(List<AuditLog> Items, int Total)> GetPageAsync(AuditLogFilter filter, int page, int pageSize)
    {
        var q = Filtered(filter);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(l => l.Timestamp).ThenByDescending(l => l.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public Task<List<AuditLog>> GetFilteredAsync(AuditLogFilter filter, int max = 5000) =>
        Filtered(filter).OrderByDescending(l => l.Timestamp).ThenByDescending(l => l.Id).Take(max).ToListAsync();

    public Task<List<string>> GetActionsAsync() =>
        _context.AuditLogs.AsNoTracking().Select(l => l.Action).Distinct().OrderBy(a => a).ToListAsync();

    public Task<List<string>> GetEntitiesAsync() =>
        _context.AuditLogs.AsNoTracking().Select(l => l.Entity).Distinct().OrderBy(a => a).ToListAsync();
}
