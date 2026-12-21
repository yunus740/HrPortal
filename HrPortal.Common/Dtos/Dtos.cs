using HrPortal.Common.Models;

namespace HrPortal.Common.Dtos;

// ---- Auth ----
public record LoginRequest(string Email, string Password);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public record LoginResponse(string Token, EmployeeDto User);

// ---- Çalışan / organizasyon ----
public record EmployeeDto(int Id, string FullName, string Email, string Role, bool IsActive, string? Phone,
    int DepartmentId, string Department, int JobTitleId, string JobTitle, DateTime HireDate,
    decimal? Salary, int AnnualLeaveDays);

public record EmployeeSaveRequest(string FullName, string Email, string? Password, string? Phone,
    int DepartmentId, int JobTitleId, DateTime HireDate, decimal Salary, int AnnualLeaveDays, string? Role);

public record DepartmentDto(int Id, string Name, string? Description, int EmployeeCount);
public record DepartmentSaveRequest(string Name, string? Description);
public record JobTitleDto(int Id, string Title);
public record JobTitleSaveRequest(string Title);

// ---- İzin ----
public record LeaveTypeDto(int Id, string Name, bool CountsAgainstBalance);
public record LeaveCreateRequest(int LeaveTypeId, DateTime StartDate, DateTime EndDate, string? Reason);
public record LeaveReviewRequest(string? Note);
public record LeaveBalanceDto(int Entitlement, int Used, int Pending, int Remaining);

public record LeaveDto(int Id, int EmployeeId, string EmployeeName, string Department, int LeaveTypeId,
    string LeaveType, DateTime StartDate, DateTime EndDate, int Days, string? Reason, LeaveStatus Status,
    DateTime CreatedAt, string? ReviewedBy, DateTime? ReviewedAt, string? ReviewNote);

public record HolidayDto(DateTime Date, string Name);
public record CalendarLeaveDto(int EmployeeId, string Employee, string Department, string LeaveType, DateTime StartDate, DateTime EndDate);

// ---- Duyuru ----
public record AnnouncementDto(int Id, string Title, string Body, string Author, DateTime CreatedAt);
public record AnnouncementSaveRequest(string Title, string Body);

// ---- Dashboard ----
public record DeptCountDto(string Department, int Count);
public record OnLeaveDto(string Employee, string Department, string LeaveType, DateTime EndDate);
public record NewHireDto(string Employee, string Department, string JobTitle, DateTime HireDate);

public record DashboardDto(int TotalEmployees, int ActiveEmployees, int PendingLeaves,
    List<DeptCountDto> ByDepartment, List<OnLeaveDto> OnLeaveToday, List<NewHireDto> NewHires,
    LeaveBalanceDto MyBalance, List<AnnouncementDto> Announcements);

// ---- Ek ödemeler (fazla mesai / satış primi / görev primi) ----
public record OvertimeCreateRequest(int EmployeeId, DateTime WorkDate, decimal Hours, string? Note);
public record SalesCreateRequest(int EmployeeId, DateTime SaleDate, decimal Amount, string? Customer);
public record TaskBonusCreateRequest(int EmployeeId, string Title, DateTime CompletedDate, decimal Amount, string? Note);

public record OvertimeDto(int Id, int EmployeeId, string EmployeeName, DateTime WorkDate, decimal Hours,
    decimal Multiplier, decimal HourlyRate, decimal Pay, string? Note, string CreatedBy);
public record SalesDto(int Id, int EmployeeId, string EmployeeName, DateTime SaleDate, decimal Amount,
    decimal CommissionRate, decimal Commission, string? Customer, string CreatedBy);
public record TaskBonusDto(int Id, int EmployeeId, string EmployeeName, string Title, DateTime CompletedDate,
    decimal Amount, string? Note, string CreatedBy);

// Bir çalışanın bir aylık bordro özeti: temel maaş + ek ödemeler
public record PayrollDto(int EmployeeId, string EmployeeName, string Department, int Year, int Month,
    decimal BaseSalary, decimal OvertimeHours, decimal OvertimePay, decimal SalesTotal, decimal SalesCommission,
    int TaskCount, decimal TaskBonus, decimal ExtraTotal, decimal TotalPay);

public record PayrollDetailDto(PayrollDto Summary, List<OvertimeDto> Overtime, List<SalesDto> Sales, List<TaskBonusDto> Tasks);

public record PayrollOptionsDto(decimal MonthlyWorkHours, decimal OvertimeMultiplier, decimal HolidayOvertimeMultiplier,
    decimal SalesCommissionRate, decimal MaxOvertimeHoursPerDay);

// ---- Log ----
public record AuditLogDto(int Id, DateTime Timestamp, string Level, int? UserId, string UserName, string Action,
    string Entity, string? EntityId, string? Details, string? IpAddress);
public record PagedResult<T>(List<T> Items, int Total, int Page, int PageSize);
public record LogMetaDto(List<string> Actions, List<string> Entities, string[] Levels);
