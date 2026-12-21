namespace HrPortal.Common.Models;

// Sistem logu: kim, ne zaman, neyi yaptı. Çalışan silinse bile log korunsun diye Employee'ye FK yoktur.
public class AuditLog
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string Level { get; set; } = LogLevels.Info;
    public int? UserId { get; set; }
    public string UserName { get; set; } = "Sistem";
    public string Action { get; set; } = string.Empty;   // LogActions
    public string Entity { get; set; } = string.Empty;   // LogEntities
    public string? EntityId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
}
