using Microsoft.EntityFrameworkCore;
using HrPortal.Common.Models;
using HrPortal.Data;
using HrPortal.DataAccess.Interfaces;

namespace HrPortal.DataAccess.Concrete;

public class SalesRepository : ISalesRepository
{
    private readonly AppDbContext _context;
    public SalesRepository(AppDbContext context) => _context = context;

    public async Task<List<SalesRecord>> GetByMonthAsync(int year, int month, int? employeeId = null)
    {
        var monthStart = new DateTime(year, month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var query = _context.SalesRecords.AsNoTracking().Include(r => r.Employee)
            .Where(r => r.SaleDate >= monthStart && r.SaleDate < monthEnd);
        if (employeeId.HasValue) query = query.Where(r => r.EmployeeId == employeeId.Value);
        return await query.OrderByDescending(r => r.SaleDate).ThenByDescending(r => r.Id).ToListAsync();
    }

    public async Task<SalesRecord?> GetByIdAsync(int id) => await _context.SalesRecords.FindAsync(id);

    public async Task<SalesRecord> InsertAsync(SalesRecord record)
    {
        await _context.SalesRecords.AddAsync(record);
        await _context.SaveChangesAsync();
        return record;
    }

    public async Task<SalesRecord> UpdateAsync(SalesRecord record)
    {
        _context.SalesRecords.Update(record);
        await _context.SaveChangesAsync();
        return record;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _context.SalesRecords.FindAsync(id);
        if (entity == null) return false;
        _context.SalesRecords.Remove(entity);
        await _context.SaveChangesAsync();
        return true;
    }
}
