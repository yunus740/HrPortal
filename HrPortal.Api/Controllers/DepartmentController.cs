using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HrPortal.Common.Dtos;
using HrPortal.Common.Models;
using HrPortal.DataAccess.Interfaces;
using HrPortal.Services.Logging;

namespace HrPortal.Api.Controllers;

[Route("api/[controller]")]
public class DepartmentController : ApiControllerBase
{
    private readonly IDepartmentRepository _departments;
    private readonly IEmployeeRepository _employees;
    private readonly IAuditLogger _audit;

    public DepartmentController(IDepartmentRepository departments, IEmployeeRepository employees, IAuditLogger audit)
    {
        _departments = departments;
        _employees = employees;
        _audit = audit;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var counts = await _employees.GetActiveCountsByDepartmentAsync();
        var list = await _departments.GetAllAsync();
        return Ok(list.Select(d => new DepartmentDto(d.Id, d.Name, d.Description, counts.GetValueOrDefault(d.Id))));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Create(DepartmentSaveRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) return BadRequest(new { message = "Departman adı gerekli." });
        var name = r.Name.Trim();
        if (await _departments.NameExistsAsync(name))
            return Conflict(new { message = "Bu departman zaten var." });

        var created = await _departments.InsertAsync(new Department { Name = name, Description = r.Description?.Trim() });
        await _audit.LogAsync(LogActions.Create, LogEntities.Department, created.Id.ToString(), $"Departman eklendi: {created.Name}");
        return Ok(new DepartmentDto(created.Id, created.Name, created.Description, 0));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Update(int id, DepartmentSaveRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) return BadRequest(new { message = "Departman adı gerekli." });
        var d = await _departments.GetByIdAsync(id);
        if (d == null) return NotFound();

        var newName = r.Name.Trim();
        if (await _departments.NameExistsAsync(newName, id))
            return Conflict(new { message = "Bu isimde başka bir departman var." });

        var oldName = d.Name;
        d.Name = newName;
        d.Description = r.Description?.Trim();
        await _departments.UpdateAsync(d);
        await _audit.LogAsync(LogActions.Update, LogEntities.Department, id.ToString(),
            oldName == newName ? $"Departman güncellendi: {newName}" : $"Departman güncellendi: {oldName} → {newName}");
        return Ok(new DepartmentDto(d.Id, d.Name, d.Description, 0));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Delete(int id)
    {
        if (await _employees.AnyInDepartmentAsync(id))
            return Conflict(new { message = "Bu departmanda çalışanlar olduğu için silinemez." });

        var d = await _departments.GetByIdAsync(id);
        if (d == null) return NotFound();
        var name = d.Name;
        await _departments.DeleteAsync(id);
        await _audit.LogAsync(LogActions.Delete, LogEntities.Department, id.ToString(), $"Departman silindi: {name}", LogLevels.Warning);
        return NoContent();
    }
}
