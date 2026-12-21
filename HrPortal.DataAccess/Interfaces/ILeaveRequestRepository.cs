using HrPortal.Common.Models;

namespace HrPortal.DataAccess.Interfaces;

/// <summary>LeaveRequests tablosuna erişim.</summary>
public interface ILeaveRequestRepository
{
    /// <summary>Çalışan (+departman) ve izin türüyle birlikte; isteğe bağlı duruma göre filtreli.</summary>
    Task<List<LeaveRequest>> GetAllWithDetailsAsync(LeaveStatus? status = null);
    Task<List<LeaveRequest>> GetByEmployeeWithDetailsAsync(int employeeId);
    /// <summary>Bakiye hesabı için: çalışanın tüm talepleri, izin türüyle.</summary>
    Task<List<LeaveRequest>> GetByEmployeeWithTypeAsync(int employeeId);
    /// <summary>Çakışma kontrolü için: çalışanın bekleyen + onaylı talepleri.</summary>
    Task<List<LeaveRequest>> GetOpenByEmployeeAsync(int employeeId);
    /// <summary>Takvim / "bugün izinde" için onaylı talepler.</summary>
    Task<List<LeaveRequest>> GetApprovedWithDetailsAsync();
    /// <summary>employeeId verilirse yalnızca o çalışanın bekleyenleri sayılır.</summary>
    Task<int> CountPendingAsync(int? employeeId = null);
    Task<LeaveRequest?> GetByIdAsync(int id);
    Task<LeaveRequest> InsertAsync(LeaveRequest request);
    Task<LeaveRequest> UpdateAsync(LeaveRequest request);
    Task<bool> DeleteAsync(int id);
}
