using HrPortal.Common.Models;

namespace HrPortal.Services.Logging;

/// <summary>
/// Denetim (audit) logu: kim, ne zaman, neyi yaptı. Kayıtlar AuditLogs tablosuna ve konsola yazılır.
/// Log yazarken oluşan hata asıl işlemi bozmaz.
/// </summary>
public interface IAuditLogger
{
    /// <summary>Giriş yapmış kullanıcı adına (JWT'den okunur) log yazar. Giriş yoksa "Sistem" görünür.</summary>
    Task LogAsync(string action, string entity, string? entityId = null, string? details = null, string level = LogLevels.Info);

    /// <summary>Kullanıcıyı elle belirterek log yazar (örn. giriş denemesinde henüz token yoktur).</summary>
    Task LogAsUserAsync(int? userId, string userName, string action, string entity, string? entityId = null,
        string? details = null, string level = LogLevels.Info);
}
