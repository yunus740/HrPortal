using HrPortal.Common.Models;

namespace HrPortal.DataAccess.Interfaces;

/// <summary>LeaveTypes tablosuna erişim.</summary>
public interface ILeaveTypeRepository
{
    Task<List<LeaveType>> GetAllAsync();
    Task<LeaveType?> GetByIdAsync(int id);
    Task<LeaveType> InsertAsync(LeaveType leaveType);
    Task<LeaveType> UpdateAsync(LeaveType leaveType);
    Task<bool> DeleteAsync(int id);
}
