using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using HrPortal.Common.Models;
using HrPortal.DataAccess.Interfaces;

namespace HrPortal.Services.Logging;

public class AuditLogger : IAuditLogger
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<AuditLogger> _logger;

    public AuditLogger(IServiceScopeFactory scopes, IHttpContextAccessor http, ILogger<AuditLogger> logger)
    {
        _scopes = scopes;
        _http = http;
        _logger = logger;
    }

    public Task LogAsync(string action, string entity, string? entityId = null, string? details = null, string level = LogLevels.Info)
    {
        int? userId = null;
        var userName = "Sistem";
        var user = _http.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated == true)
        {
            if (int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) userId = id;
            userName = user.FindFirstValue(ClaimTypes.Name) ?? userName;
        }
        return LogAsUserAsync(userId, userName, action, entity, entityId, details, level);
    }

    public async Task LogAsUserAsync(int? userId, string userName, string action, string entity, string? entityId = null,
        string? details = null, string level = LogLevels.Info)
    {
        var ip = _http.HttpContext?.Connection.RemoteIpAddress?.ToString();

        _logger.Log(level switch
        {
            LogLevels.Error => LogLevel.Error,
            LogLevels.Warning => LogLevel.Warning,
            _ => LogLevel.Information
        }, "[{Action}] {Entity} {EntityId} - {User}: {Details}", action, entity, entityId, userName, details);

        try
        {
            // Her log kendi kapsamında (ayrı DbContext ile) yazılır: istekteki bir hata log yazımını engellemez.
            using var scope = _scopes.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<IAuditLogRepository>();
            await repo.InsertAsync(new AuditLog
            {
                Timestamp = DateTime.UtcNow,
                Level = level,
                UserId = userId,
                UserName = Trim(userName, 150) ?? "Sistem",
                Action = action,
                Entity = entity,
                EntityId = Trim(entityId, 50),
                Details = Trim(details, 1000),
                IpAddress = Trim(ip, 64)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Denetim logu veritabanına yazılamadı: {Action} {Entity}", action, entity);
        }
    }

    private static string? Trim(string? s, int max) => s == null ? null : (s.Length > max ? s[..max] : s);
}
