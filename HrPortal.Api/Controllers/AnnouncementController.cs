using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HrPortal.Common.Dtos;
using HrPortal.Common.Models;
using HrPortal.DataAccess.Interfaces;
using HrPortal.Services.Logging;

namespace HrPortal.Api.Controllers;

[Route("api/[controller]")]
public class AnnouncementController : ApiControllerBase
{
    private readonly IAnnouncementRepository _announcements;
    private readonly IAuditLogger _audit;

    public AnnouncementController(IAnnouncementRepository announcements, IAuditLogger audit)
    {
        _announcements = announcements;
        _audit = audit;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var list = await _announcements.GetLatestWithAuthorAsync();
        return Ok(list.Select(a => new AnnouncementDto(a.Id, a.Title, a.Body, a.Author?.FullName ?? "", a.CreatedAt)));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Create(AnnouncementSaveRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.Title) || string.IsNullOrWhiteSpace(r.Body))
            return BadRequest(new { message = "Başlık ve metin gerekli." });

        var a = await _announcements.InsertAsync(new Announcement
        {
            Title = r.Title.Trim(),
            Body = r.Body.Trim(),
            AuthorId = CurrentUserId
        });
        await _audit.LogAsync(LogActions.Create, LogEntities.Announcement, a.Id.ToString(), $"Duyuru yayınlandı: {a.Title}");
        return Ok(new { a.Id });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Delete(int id)
    {
        var a = await _announcements.GetByIdAsync(id);
        if (a == null) return NotFound();
        var title = a.Title;
        await _announcements.DeleteAsync(id);
        await _audit.LogAsync(LogActions.Delete, LogEntities.Announcement, id.ToString(), $"Duyuru silindi: {title}", LogLevels.Warning);
        return NoContent();
    }
}
