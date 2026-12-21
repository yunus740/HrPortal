using HrPortal.Common.Dtos;
using HrPortal.Common.Models;
using HrPortal.DataAccess.Interfaces;
using HrPortal.Services.Providers;

namespace HrPortal.Services;

/// <summary>İzin iş kuralları: iş günü hesabı, bakiye, bugün izinde olanlar.</summary>
public class LeaveService
{
    private readonly IHolidayProvider _holidays;
    private readonly ILeaveRequestRepository _requests;

    public LeaveService(IHolidayProvider holidays, ILeaveRequestRepository requests)
    {
        _holidays = holidays;
        _requests = requests;
    }

    public async Task<ISet<DateTime>> GetHolidaySetAsync(DateTime start, DateTime end, CancellationToken ct = default)
    {
        var set = new HashSet<DateTime>();
        for (int year = start.Year; year <= end.Year; year++)
            foreach (var h in await _holidays.GetHolidaysAsync(year, ct))
                set.Add(h.Date.Date);
        return set;
    }

    public async Task<int> CountDaysAsync(DateTime start, DateTime end, CancellationToken ct = default)
    {
        var holidays = await GetHolidaySetAsync(start, end, ct);
        return LeaveCalculator.CountWorkingDays(start, end, holidays);
    }

    /// <summary>Yalnızca "yıllık izin hakkından düşen" türler (örn. Yıllık İzin) bakiyeyi etkiler.</summary>
    public async Task<LeaveBalanceDto> GetBalanceAsync(Employee employee, int? year = null)
    {
        var y = year ?? DateTime.Today.Year;
        var all = await _requests.GetByEmployeeWithTypeAsync(employee.Id);

        var counted = all.Where(r => r.LeaveType != null && r.LeaveType.CountsAgainstBalance && r.StartDate.Year == y).ToList();
        var used = counted.Where(r => r.Status == LeaveStatus.Approved).Sum(r => r.Days);
        var pending = counted.Where(r => r.Status == LeaveStatus.Pending).Sum(r => r.Days);

        return new LeaveBalanceDto(employee.AnnualLeaveDays, used, pending, employee.AnnualLeaveDays - used - pending);
    }

    public async Task<List<OnLeaveDto>> GetOnLeaveAsync(DateTime date)
    {
        var d = date.Date;
        var list = await _requests.GetApprovedWithDetailsAsync();

        return list.Where(r => r.StartDate.Date <= d && r.EndDate.Date >= d)
            .OrderBy(r => r.Employee!.FullName)
            .Select(r => new OnLeaveDto(r.Employee!.FullName, r.Employee.Department?.Name ?? "", r.LeaveType!.Name, r.EndDate))
            .ToList();
    }

    /// <summary>Verilen aralıkla kesişen onaylı izinler (ekip takvimi için).</summary>
    public async Task<List<CalendarLeaveDto>> GetCalendarAsync(DateTime from, DateTime to)
    {
        var list = await _requests.GetApprovedWithDetailsAsync();

        return list.Where(r => r.StartDate.Date <= to.Date && r.EndDate.Date >= from.Date)
            .OrderBy(r => r.Employee!.FullName).ThenBy(r => r.StartDate)
            .Select(r => new CalendarLeaveDto(r.EmployeeId, r.Employee!.FullName, r.Employee.Department?.Name ?? "",
                r.LeaveType!.Name, r.StartDate, r.EndDate))
            .ToList();
    }
}
