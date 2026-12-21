using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HrPortal.Common.Dtos;
using HrPortal.Common.Models;
using HrPortal.DataAccess.Interfaces;
using HrPortal.Services.Logging;

namespace HrPortal.Api.Controllers;

[Route("api/[controller]")]
public class JobTitleController : ApiControllerBase
{
    private readonly IJobTitleRepository _titles;
    private readonly IEmployeeRepository _employees;
    private readonly IAuditLogger _audit;

    public JobTitleController(IJobTitleRepository titles, IEmployeeRepository employees, IAuditLogger audit)
    {
        _titles = titles;
        _employees = employees;
        _audit = audit;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok((await _titles.GetAllAsync()).Select(t => new JobTitleDto(t.Id, t.Title)));

    [HttpPost]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Create(JobTitleSaveRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.Title)) return BadRequest(new { message = "Ünvan gerekli." });
        var title = r.Title.Trim();
        if (await _titles.TitleExistsAsync(title))
            return Conflict(new { message = "Bu ünvan zaten var." });

        var created = await _titles.InsertAsync(new JobTitle { Title = title });
        await _audit.LogAsync(LogActions.Create, LogEntities.JobTitle, created.Id.ToString(), $"Ünvan eklendi: {created.Title}");
        return Ok(new JobTitleDto(created.Id, created.Title));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Delete(int id)
    {
        if (await _employees.AnyWithJobTitleAsync(id))
            return Conflict(new { message = "Bu ünvanı kullanan çalışanlar olduğu için silinemez." });

        var t = await _titles.GetByIdAsync(id);
        if (t == null) return NotFound();
        var title = t.Title;
        await _titles.DeleteAsync(id);
        await _audit.LogAsync(LogActions.Delete, LogEntities.JobTitle, id.ToString(), $"Ünvan silindi: {title}", LogLevels.Warning);
        return NoContent();
    }
}
