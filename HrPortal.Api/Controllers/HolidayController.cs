using Microsoft.AspNetCore.Mvc;
using HrPortal.Services.Providers;

namespace HrPortal.Api.Controllers;

// Harici web servisten (Nager.Date) Türkiye resmi tatillerini getirir.
[Route("api/[controller]")]
public class HolidayController : ApiControllerBase
{
    private readonly IHolidayProvider _holidays;
    public HolidayController(IHolidayProvider holidays) => _holidays = holidays;

    [HttpGet("{year:int}")]
    public async Task<IActionResult> Get(int year, CancellationToken ct)
    {
        if (year < 2000 || year > 2100) return BadRequest(new { message = "Geçersiz yıl." });
        return Ok(await _holidays.GetHolidaysAsync(year, ct));
    }
}
