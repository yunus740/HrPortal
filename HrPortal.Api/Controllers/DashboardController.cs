using Microsoft.AspNetCore.Mvc;
using HrPortal.Common.Dtos;
using HrPortal.Common.Models;
using HrPortal.DataAccess.Interfaces;
using HrPortal.Services;

namespace HrPortal.Api.Controllers;

[Route("api/[controller]")]
public class DashboardController : ApiControllerBase
{
    private readonly IEmployeeRepository _employees;
    private readonly ILeaveRequestRepository _leaves;
    private readonly IAnnouncementRepository _announcements;
    private readonly LeaveService _service;

    public DashboardController(IEmployeeRepository employees, ILeaveRequestRepository leaves,
        IAnnouncementRepository announcements, LeaveService service)
    {
        _employees = employees;
        _leaves = leaves;
        _announcements = announcements;
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var all = await _employees.GetAllWithDetailsAsync();
        var active = all.Where(e => e.IsActive).ToList();

        var byDepartment = active.GroupBy(e => e.Department?.Name ?? "-")
            .Select(g => new DeptCountDto(g.Key, g.Count())).OrderByDescending(x => x.Count).ToList();

        var since = DateTime.Today.AddDays(-90);
        var newHires = active.Where(e => e.HireDate.Date >= since).OrderByDescending(e => e.HireDate).Take(5)
            .Select(e => new NewHireDto(e.FullName, e.Department?.Name ?? "", e.JobTitle?.Title ?? "", e.HireDate)).ToList();

        // İK için tüm bekleyen talepler, çalışan için yalnızca kendi bekleyenleri
        var pending = await _leaves.CountPendingAsync(IsHr ? null : CurrentUserId);

        var me = all.First(e => e.Id == CurrentUserId);
        var balance = await _service.GetBalanceAsync(me);
        var onLeave = await _service.GetOnLeaveAsync(DateTime.Today);

        var news = (await _announcements.GetLatestWithAuthorAsync(5))
            .Select(a => new AnnouncementDto(a.Id, a.Title, a.Body, a.Author?.FullName ?? "", a.CreatedAt)).ToList();

        return Ok(new DashboardDto(all.Count, active.Count, pending, byDepartment, onLeave, newHires, balance, news));
    }
}
