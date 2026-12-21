using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HrPortal.Common.Models;

namespace HrPortal.Api.Controllers;

/// <summary>Giriş yapmış kullanıcı gerektiren tüm controller'ların ortak tabanı.</summary>
[ApiController]
[Authorize]
public abstract class ApiControllerBase : ControllerBase
{
    protected int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    protected bool IsAdmin => User.IsInRole(Roles.Admin);
    protected bool IsHr => User.IsInRole(Roles.HR) || User.IsInRole(Roles.Admin);
}
