using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HrPortal.Api.Security;
using HrPortal.Common.Dtos;
using HrPortal.Common.Models;
using HrPortal.DataAccess.Interfaces;
using HrPortal.Services.Logging;

namespace HrPortal.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IEmployeeRepository _employees;
    private readonly JwtService _jwt;
    private readonly IAuditLogger _audit;

    public AuthController(IEmployeeRepository employees, JwtService jwt, IAuditLogger audit)
    {
        _employees = employees;
        _jwt = jwt;
        _audit = audit;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest r)
    {
        var email = (r.Email ?? "").Trim().ToLowerInvariant();
        var emp = await _employees.GetByEmailWithDetailsAsync(email);

        if (emp == null || !emp.IsActive || !BCrypt.Net.BCrypt.Verify(r.Password ?? "", emp.PasswordHash))
        {
            // Kullanıcıya sebep söylenmez (güvenlik); logda sebep görünür.
            var reason = emp == null ? "Böyle bir kullanıcı yok" : !emp.IsActive ? "Hesap pasif" : "Şifre hatalı";
            await _audit.LogAsUserAsync(emp?.Id, emp?.FullName ?? email, LogActions.LoginFailed, LogEntities.Auth,
                emp?.Id.ToString(), $"Başarısız giriş denemesi ({email}): {reason}", LogLevels.Warning);
            return Unauthorized(new { message = "E-posta veya şifre hatalı." });
        }

        await _audit.LogAsUserAsync(emp.Id, emp.FullName, LogActions.Login, LogEntities.Auth, emp.Id.ToString(),
            $"Giriş yapıldı ({emp.Role})");

        var includeSalary = true; // kişi kendi maaşını görebilir
        return Ok(new LoginResponse(_jwt.CreateToken(emp), Mappers.ToDto(emp, includeSalary)));
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest r)
    {
        var id = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
        var emp = await _employees.GetByIdAsync(id);
        if (emp == null) return NotFound();

        if (!BCrypt.Net.BCrypt.Verify(r.CurrentPassword ?? "", emp.PasswordHash))
        {
            await _audit.LogAsync(LogActions.PasswordChanged, LogEntities.Auth, id.ToString(),
                "Şifre değiştirme başarısız: mevcut şifre hatalı", LogLevels.Warning);
            return BadRequest(new { message = "Mevcut şifre hatalı." });
        }
        if ((r.NewPassword ?? "").Length < 6)
            return BadRequest(new { message = "Yeni şifre en az 6 karakter olmalı." });

        emp.PasswordHash = BCrypt.Net.BCrypt.HashPassword(r.NewPassword);
        await _employees.UpdateAsync(emp);
        await _audit.LogAsync(LogActions.PasswordChanged, LogEntities.Auth, id.ToString(), "Şifre değiştirildi");
        return NoContent();
    }
}
