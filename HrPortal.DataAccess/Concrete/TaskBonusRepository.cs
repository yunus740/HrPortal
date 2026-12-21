using Microsoft.EntityFrameworkCore;
using HrPortal.Common.Models;
using HrPortal.Data;
using HrPortal.DataAccess.Interfaces;

namespace HrPortal.DataAccess.Concrete;

public class TaskBonusRepository : ITaskBonusRepository
{
    private readonly AppDbContext _context;
    public TaskBonusRepository(AppDbContext context) => _context = context;

    public async Task<List<TaskBonus>> GetByMonthAsync(int year, int month, int? employeeId = null)
    {
        var monthStart = new DateTime(year, month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var query = _context.TaskBonuses.AsNoTracking().Include(r => r.Employee)
            .Where(r => r.CompletedDate >= monthStart && r.CompletedDate < monthEnd);
        if (employeeId.HasValue) query = query.Where(r => r.EmployeeId == employeeId.Value);
        return await query.OrderByDescending(r => r.CompletedDate).ThenByDescending(r => r.Id).ToListAsync();
    }

    public async Task<TaskBonus?> GetByIdAsync(int id) => await _context.TaskBonuses.FindAsync(id);

    public async Task<TaskBonus> InsertAsync(TaskBonus record)
    {
        await _context.TaskBonuses.AddAsync(record);
        await _context.SaveChangesAsync();
        return record;
    }

    public async Task<TaskBonus> UpdateAsync(TaskBonus record)
    {
        _context.TaskBonuses.Update(record);
        await _context.SaveChangesAsync();
        return record;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _context.TaskBonuses.FindAsync(id);
        if (entity == null) return false;
        _context.TaskBonuses.Remove(entity);
        await _context.SaveChangesAsync();
        return true;
    }
}
