using HrPortal.Common.Models;

namespace HrPortal.DataAccess.Interfaces;

/// <summary>Log sorgusu filtresi. Boş bırakılan alanlar uygulanmaz.</summary>
public record AuditLogFilter(DateTime? From = null, DateTime? To = null, string? Level = null, string? Action = null,
    string? Entity = null, int? UserId = null, string? Search = null);

/// <summary>AuditLogs tablosuna erişim. Loglar değiştirilmez/silinmez; yalnızca eklenir ve okunur.</summary>
public interface IAuditLogRepository
{
    Task InsertAsync(AuditLog log);
    /// <summary>En yeni başta, sayfalı.</summary>
    Task<(List<AuditLog> Items, int Total)> GetPageAsync(AuditLogFilter filter, int page, int pageSize);
    /// <summary>CSV dışa aktarma için en yeni max kayıt.</summary>
    Task<List<AuditLog>> GetFilteredAsync(AuditLogFilter filter, int max = 5000);
    Task<List<string>> GetActionsAsync();
    Task<List<string>> GetEntitiesAsync();
}
