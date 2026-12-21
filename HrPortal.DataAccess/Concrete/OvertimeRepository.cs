using Microsoft.EntityFrameworkCore;
using HrPortal.Common.Models;
using HrPortal.Data;
using HrPortal.DataAccess.Interfaces;

namespace HrPortal.DataAccess.Concrete;

public class OvertimeRepository : IOvertimeRepository
{
    private readonly AppDbContext _context;
    public OvertimeRepository(AppDbContext context) => _context = context;

    public async Task<List<OvertimeRecord>> GetByMonthAsync(int year, int month, int? employeeId = null)
    {
        var monthStart = new DateTime(year, month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var query = _context.OvertimeRecords.AsNoTracking().Include(r => r.Employee)
            .Where(r => r.WorkDate >= monthStart && r.WorkDate < monthEnd);
        if (employeeId.HasValue) query = query.Where(r => r.EmployeeId == employeeId.Value);
        return await query.OrderByDescending(r => r.WorkDate).ThenByDescending(r => r.Id).ToListAsync();
    }

    public async Task<OvertimeRecord?> GetByIdAsync(int id) => await _context.OvertimeRecords.FindAsync(id);

    public async Task<OvertimeRecord> InsertAsync(OvertimeRecord record)
    {
        await _context.OvertimeRecords.AddAsync(record);
        await _context.SaveChangesAsync();
        return record;
    }

    public async Task<OvertimeRecord> UpdateAsync(OvertimeRecord record)
    {
        _context.OvertimeRecords.Update(record);
        await _context.SaveChangesAsync();
        return record;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _context.OvertimeRecords.FindAsync(id);
        if (entity == null) return false;
        _context.OvertimeRecords.Remove(entity);
        await _context.SaveChangesAsync();
        return true;
    }
}
