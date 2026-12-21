using Microsoft.Extensions.Options;
using HrPortal.Common.Dtos;
using HrPortal.Common.Models;
using HrPortal.DataAccess.Interfaces;
using HrPortal.Services.Providers;

namespace HrPortal.Services.Payroll;

/// <summary>
/// Ek ödeme iş kuralları: fazla mesai, satış primi ve görev primi kayıtlarını oluşturur
/// ve çalışanın aylık "temel maaş + ek ödemeler" özetini hesaplar.
/// </summary>
public class PayrollService
{
    private readonly IEmployeeRepository _employees;
    private readonly IOvertimeRepository _overtime;
    private readonly ISalesRepository _sales;
    private readonly ITaskBonusRepository _tasks;
    private readonly IHolidayProvider _holidays;
    private readonly PayrollOptions _opt;

    public PayrollService(IEmployeeRepository employees, IOvertimeRepository overtime, ISalesRepository sales,
        ITaskBonusRepository tasks, IHolidayProvider holidays, IOptions<PayrollOptions> options)
    {
        _employees = employees;
        _overtime = overtime;
        _sales = sales;
        _tasks = tasks;
        _holidays = holidays;
        _opt = options.Value;
    }

    public PayrollOptions Options => _opt;

    // ---------------- Kayıt oluşturma ----------------

    /// <summary>Pazar ve resmi tatilde çalışılmışsa yüksek, diğer günlerde normal çarpan.</summary>
    public async Task<decimal> GetOvertimeMultiplierAsync(DateTime date, CancellationToken ct = default)
    {
        if (date.DayOfWeek == DayOfWeek.Sunday) return _opt.HolidayOvertimeMultiplier;
        var holidays = await _holidays.GetHolidaysAsync(date.Year, ct);
        return holidays.Any(h => h.Date.Date == date.Date) ? _opt.HolidayOvertimeMultiplier : _opt.OvertimeMultiplier;
    }

    /// <summary>Çalışanın o gün için daha önce girilmiş fazla mesai saati toplamı.</summary>
    public async Task<decimal> GetOvertimeHoursOnDayAsync(int employeeId, DateTime date)
    {
        var month = await _overtime.GetByMonthAsync(date.Year, date.Month, employeeId);
        return month.Where(r => r.WorkDate.Date == date.Date).Sum(r => r.Hours);
    }

    public async Task<OvertimeRecord> AddOvertimeAsync(Employee employee, DateTime date, decimal hours, string? note,
        int createdById, CancellationToken ct = default)
    {
        var multiplier = await GetOvertimeMultiplierAsync(date, ct);
        var rate = PayrollCalculator.HourlyRate(employee.Salary, _opt.MonthlyWorkHours);
        return await _overtime.InsertAsync(new OvertimeRecord
        {
            EmployeeId = employee.Id,
            WorkDate = date.Date,
            Hours = hours,
            Multiplier = multiplier,
            HourlyRate = rate,
            Pay = PayrollCalculator.OvertimePay(rate, hours, multiplier),
            Note = Clean(note),
            CreatedById = createdById
        });
    }

    public Task<SalesRecord> AddSaleAsync(Employee employee, DateTime date, decimal amount, string? customer, int createdById)
    {
        var rate = _opt.SalesCommissionRate;
        return _sales.InsertAsync(new SalesRecord
        {
            EmployeeId = employee.Id,
            SaleDate = date.Date,
            Amount = amount,
            CommissionRate = rate,
            Commission = PayrollCalculator.Commission(amount, rate),
            Customer = Clean(customer),
            CreatedById = createdById
        });
    }

    public Task<TaskBonus> AddTaskBonusAsync(Employee employee, string title, DateTime date, decimal amount, string? note, int createdById) =>
        _tasks.InsertAsync(new TaskBonus
        {
            EmployeeId = employee.Id,
            Title = title.Trim(),
            CompletedDate = date.Date,
            Amount = amount,
            Note = Clean(note),
            CreatedById = createdById
        });

    private static string? Clean(string? s)
    {
        s = s?.Trim();
        if (string.IsNullOrEmpty(s)) return null;
        return s.Length > 300 ? s[..300] : s;
    }

    // ---------------- Özetler ----------------

    private static PayrollDto Summarize(Employee e, int year, int month,
        IReadOnlyCollection<OvertimeRecord> ot, IReadOnlyCollection<SalesRecord> sl, IReadOnlyCollection<TaskBonus> tk)
    {
        var overtimePay = ot.Sum(x => x.Pay);
        var commission = sl.Sum(x => x.Commission);
        var taskBonus = tk.Sum(x => x.Amount);
        var extra = overtimePay + commission + taskBonus;
        return new PayrollDto(e.Id, e.FullName, e.Department?.Name ?? "", year, month, e.Salary,
            ot.Sum(x => x.Hours), overtimePay, sl.Sum(x => x.Amount), commission,
            tk.Count, taskBonus, extra, e.Salary + extra);
    }

    /// <summary>Tüm aktif çalışanların o ayki özeti (İK ekranı için).</summary>
    public async Task<List<PayrollDto>> GetAllSummariesAsync(int year, int month)
    {
        var employees = await _employees.GetAllWithDetailsAsync(onlyActive: true);
        var ot = (await _overtime.GetByMonthAsync(year, month)).ToLookup(x => x.EmployeeId);
        var sl = (await _sales.GetByMonthAsync(year, month)).ToLookup(x => x.EmployeeId);
        var tk = (await _tasks.GetByMonthAsync(year, month)).ToLookup(x => x.EmployeeId);

        return employees
            .Select(e => Summarize(e, year, month, ot[e.Id].ToList(), sl[e.Id].ToList(), tk[e.Id].ToList()))
            .ToList();
    }

    /// <summary>Bir çalışanın o ayki özeti ve tüm kayıtları.</summary>
    public async Task<PayrollDetailDto?> GetDetailAsync(int employeeId, int year, int month)
    {
        var emp = await _employees.GetByIdWithDetailsAsync(employeeId);
        if (emp == null) return null;

        var ot = await _overtime.GetByMonthAsync(year, month, employeeId);
        var sl = await _sales.GetByMonthAsync(year, month, employeeId);
        var tk = await _tasks.GetByMonthAsync(year, month, employeeId);

        var creatorIds = ot.Select(x => x.CreatedById).Concat(sl.Select(x => x.CreatedById))
            .Concat(tk.Select(x => x.CreatedById)).Distinct().ToList();
        var names = creatorIds.Count > 0 ? await _employees.GetNamesAsync(creatorIds) : new Dictionary<int, string>();
        string By(int id) => names.TryGetValue(id, out var n) ? n : "—";

        return new PayrollDetailDto(
            Summarize(emp, year, month, ot, sl, tk),
            ot.Select(x => new OvertimeDto(x.Id, x.EmployeeId, emp.FullName, x.WorkDate, x.Hours, x.Multiplier,
                x.HourlyRate, x.Pay, x.Note, By(x.CreatedById))).ToList(),
            sl.Select(x => new SalesDto(x.Id, x.EmployeeId, emp.FullName, x.SaleDate, x.Amount, x.CommissionRate,
                x.Commission, x.Customer, By(x.CreatedById))).ToList(),
            tk.Select(x => new TaskBonusDto(x.Id, x.EmployeeId, emp.FullName, x.Title, x.CompletedDate, x.Amount,
                x.Note, By(x.CreatedById))).ToList());
    }
}
