using Microsoft.EntityFrameworkCore;
using HrPortal.Common.Models;
using HrPortal.Data;
using HrPortal.DataAccess.Interfaces;

namespace HrPortal.DataAccess.Concrete;

public class LeaveTypeRepository : ILeaveTypeRepository
{
    private readonly AppDbContext _context;
    public LeaveTypeRepository(AppDbContext context) => _context = context;

    public Task<List<LeaveType>> GetAllAsync() =>
        _context.LeaveTypes.AsNoTracking().OrderBy(t => t.Id).ToListAsync();

    public async Task<LeaveType?> GetByIdAsync(int id) => await _context.LeaveTypes.FindAsync(id);

    public async Task<LeaveType> InsertAsync(LeaveType leaveType)
    {
        await _context.LeaveTypes.AddAsync(leaveType);
        await _context.SaveChangesAsync();
        return leaveType;
    }

    public async Task<LeaveType> UpdateAsync(LeaveType leaveType)
    {
        _context.LeaveTypes.Update(leaveType);
        await _context.SaveChangesAsync();
        return leaveType;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _context.LeaveTypes.FindAsync(id);
        if (entity == null) return false;
        _context.LeaveTypes.Remove(entity);
        await _context.SaveChangesAsync();
        return true;
    }
}
