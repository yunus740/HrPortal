using Microsoft.EntityFrameworkCore;
using HrPortal.Common.Models;
using HrPortal.Data;
using HrPortal.DataAccess.Interfaces;

namespace HrPortal.DataAccess.Concrete;

public class LeaveRequestRepository : ILeaveRequestRepository
{
    private readonly AppDbContext _context;
    public LeaveRequestRepository(AppDbContext context) => _context = context;

    private IQueryable<LeaveRequest> WithDetails() => _context.LeaveRequests.AsNoTracking()
        .Include(l => l.Employee).ThenInclude(e => e!.Department)
        .Include(l => l.LeaveType);

    public async Task<List<LeaveRequest>> GetAllWithDetailsAsync(LeaveStatus? status = null)
    {
        var query = WithDetails();
        if (status.HasValue) query = query.Where(l => l.Status == status.Value);
        return await query.ToListAsync();
    }

    public Task<List<LeaveRequest>> GetByEmployeeWithDetailsAsync(int employeeId) =>
        WithDetails().Where(l => l.EmployeeId == employeeId).ToListAsync();

    public Task<List<LeaveRequest>> GetByEmployeeWithTypeAsync(int employeeId) =>
        _context.LeaveRequests.AsNoTracking().Include(l => l.LeaveType)
            .Where(l => l.EmployeeId == employeeId).ToListAsync();

    public Task<List<LeaveRequest>> GetOpenByEmployeeAsync(int employeeId) =>
        _context.LeaveRequests.AsNoTracking()
            .Where(l => l.EmployeeId == employeeId && (l.Status == LeaveStatus.Pending || l.Status == LeaveStatus.Approved))
            .ToListAsync();

    public Task<List<LeaveRequest>> GetApprovedWithDetailsAsync() =>
        WithDetails().Where(l => l.Status == LeaveStatus.Approved).ToListAsync();

    public Task<int> CountPendingAsync(int? employeeId = null)
    {
        var query = _context.LeaveRequests.AsNoTracking().Where(l => l.Status == LeaveStatus.Pending);
        if (employeeId.HasValue) query = query.Where(l => l.EmployeeId == employeeId.Value);
        return query.CountAsync();
    }

    public async Task<LeaveRequest?> GetByIdAsync(int id) => await _context.LeaveRequests.FindAsync(id);

    public async Task<LeaveRequest> InsertAsync(LeaveRequest request)
    {
        await _context.LeaveRequests.AddAsync(request);
        await _context.SaveChangesAsync();
        return request;
    }

    public async Task<LeaveRequest> UpdateAsync(LeaveRequest request)
    {
        _context.LeaveRequests.Update(request);
        await _context.SaveChangesAsync();
        return request;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _context.LeaveRequests.FindAsync(id);
        if (entity == null) return false;
        _context.LeaveRequests.Remove(entity);
        await _context.SaveChangesAsync();
        return true;
    }
}
