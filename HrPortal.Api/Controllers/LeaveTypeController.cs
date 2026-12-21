using Microsoft.AspNetCore.Mvc;
using HrPortal.Common.Dtos;
using HrPortal.DataAccess.Interfaces;

namespace HrPortal.Api.Controllers;

[Route("api/[controller]")]
public class LeaveTypeController : ApiControllerBase
{
    private readonly ILeaveTypeRepository _types;
    public LeaveTypeController(ILeaveTypeRepository types) => _types = types;

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok((await _types.GetAllAsync()).Select(t => new LeaveTypeDto(t.Id, t.Name, t.CountsAgainstBalance)));
}
