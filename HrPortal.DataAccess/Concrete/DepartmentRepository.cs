using Microsoft.EntityFrameworkCore;
using HrPortal.Common.Models;
using HrPortal.Data;
using HrPortal.DataAccess.Interfaces;

namespace HrPortal.DataAccess.Concrete;

public class DepartmentRepository : IDepartmentRepository
{
    private readonly AppDbContext _context;
    public DepartmentRepository(AppDbContext context) => _context = context;

    public Task<List<Department>> GetAllAsync() =>
        _context.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync();

    public async Task<Department?> GetByIdAsync(int id) => await _context.Departments.FindAsync(id);

    public Task<bool> NameExistsAsync(string name, int? exceptId = null) =>
        _context.Departments.AnyAsync(d => d.Name == name && (exceptId == null || d.Id != exceptId));

    public async Task<Department> InsertAsync(Department department)
    {
        await _context.Departments.AddAsync(department);
        await _context.SaveChangesAsync();
        return department;
    }

    public async Task<Department> UpdateAsync(Department department)
    {
        _context.Departments.Update(department);
        await _context.SaveChangesAsync();
        return department;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _context.Departments.FindAsync(id);
        if (entity == null) return false;
        _context.Departments.Remove(entity);
        await _context.SaveChangesAsync();
        return true;
    }
}
