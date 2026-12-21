using Microsoft.EntityFrameworkCore;
using HrPortal.Common.Models;
using HrPortal.Data;
using HrPortal.DataAccess.Interfaces;

namespace HrPortal.DataAccess.Concrete;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly AppDbContext _context;
    public EmployeeRepository(AppDbContext context) => _context = context;

    private IQueryable<Employee> WithDetails() => _context.Employees.AsNoTracking()
        .Include(e => e.Department).Include(e => e.JobTitle);

    public async Task<List<Employee>> GetAllWithDetailsAsync(bool onlyActive = false, int? departmentId = null)
    {
        var query = WithDetails();
        if (onlyActive) query = query.Where(e => e.IsActive);
        if (departmentId.HasValue) query = query.Where(e => e.DepartmentId == departmentId.Value);
        return await query.OrderBy(e => e.FullName).ToListAsync();
    }

    public async Task<Employee?> GetByIdAsync(int id) => await _context.Employees.FindAsync(id);

    public Task<Employee?> GetByIdWithDetailsAsync(int id) =>
        WithDetails().FirstOrDefaultAsync(e => e.Id == id);

    public Task<Employee?> GetByEmailWithDetailsAsync(string email) =>
        WithDetails().FirstOrDefaultAsync(e => e.Email == email);

    public Task<bool> EmailExistsAsync(string email, int? exceptId = null) =>
        _context.Employees.AnyAsync(e => e.Email == email && (exceptId == null || e.Id != exceptId));

    public async Task<Dictionary<int, string>> GetNamesAsync(IEnumerable<int> ids)
    {
        var list = ids.Distinct().ToList();
        return await _context.Employees.AsNoTracking()
            .Where(e => list.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, e => e.FullName);
    }

    public async Task<Dictionary<int, int>> GetActiveCountsByDepartmentAsync()
    {
        var ids = await _context.Employees.AsNoTracking().Where(e => e.IsActive).Select(e => e.DepartmentId).ToListAsync();
        return ids.GroupBy(id => id).ToDictionary(g => g.Key, g => g.Count());
    }

    public Task<bool> AnyInDepartmentAsync(int departmentId) =>
        _context.Employees.AnyAsync(e => e.DepartmentId == departmentId);

    public Task<bool> AnyWithJobTitleAsync(int jobTitleId) =>
        _context.Employees.AnyAsync(e => e.JobTitleId == jobTitleId);

    public async Task<Employee> InsertAsync(Employee employee)
    {
        await _context.Employees.AddAsync(employee);
        await _context.SaveChangesAsync();
        return employee;
    }

    public async Task<Employee> UpdateAsync(Employee employee)
    {
        _context.Employees.Update(employee);
        await _context.SaveChangesAsync();
        return employee;
    }

    public async Task<DeletedEmployeeRecords?> DeleteWithRecordsAsync(int id)
    {
        var entity = await _context.Employees.FindAsync(id);
        if (entity == null) return null;

        var leaves = await _context.LeaveRequests.Where(x => x.EmployeeId == id).ToListAsync();
        var overtime = await _context.OvertimeRecords.Where(x => x.EmployeeId == id).ToListAsync();
        var sales = await _context.SalesRecords.Where(x => x.EmployeeId == id).ToListAsync();
        var taskBonuses = await _context.TaskBonuses.Where(x => x.EmployeeId == id).ToListAsync();
        var announcements = await _context.Announcements.Where(x => x.AuthorId == id).ToListAsync();

        _context.LeaveRequests.RemoveRange(leaves);
        _context.OvertimeRecords.RemoveRange(overtime);
        _context.SalesRecords.RemoveRange(sales);
        _context.TaskBonuses.RemoveRange(taskBonuses);
        _context.Announcements.RemoveRange(announcements);
        _context.Employees.Remove(entity);

        // Tek SaveChanges = tek transaction: ya hepsi silinir ya hiçbiri.
        await _context.SaveChangesAsync();
        return new DeletedEmployeeRecords(leaves.Count, overtime.Count, sales.Count, taskBonuses.Count, announcements.Count);
    }
}
