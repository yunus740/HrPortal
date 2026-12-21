namespace HrPortal.Common.Models;

public static class Roles
{
    public const string Admin = "Admin";       // her şeyi yönetir, rol verir
    public const string HR = "HR";             // çalışan, departman, izin onayı, duyuru
    public const string Employee = "Employee"; // kendi bilgileri ve izin talepleri

    public static readonly string[] All = { Admin, HR, Employee };
}

public enum LeaveStatus { Pending = 1, Approved = 2, Rejected = 3, Cancelled = 4 }

// ---- Log sistemi sabitleri (AuditLog tablosunda metin olarak saklanır) ----
public static class LogLevels
{
    public const string Info = "Info";
    public const string Warning = "Warning";
    public const string Error = "Error";
    public static readonly string[] All = { Info, Warning, Error };
}

public static class LogActions
{
    public const string Login = "Login";
    public const string LoginFailed = "LoginFailed";
    public const string PasswordChanged = "PasswordChanged";
    public const string Create = "Create";
    public const string Update = "Update";
    public const string Delete = "Delete";
    public const string RoleChanged = "RoleChanged";
    public const string StatusChanged = "StatusChanged";
    public const string Approve = "Approve";
    public const string Reject = "Reject";
    public const string Cancel = "Cancel";
    public const string Export = "Export";
    public const string Error = "Error";
}

public static class LogEntities
{
    public const string Auth = "Auth";
    public const string Employee = "Employee";
    public const string Department = "Department";
    public const string JobTitle = "JobTitle";
    public const string Leave = "Leave";
    public const string Announcement = "Announcement";
    public const string Overtime = "Overtime";
    public const string Sales = "Sales";
    public const string TaskBonus = "TaskBonus";
    public const string Payroll = "Payroll";
    public const string Log = "Log";
    public const string System = "System";
}
