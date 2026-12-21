using HrPortal.Common.Models;

namespace HrPortal.DataAccess.Interfaces;

/// <summary>OvertimeRecords (fazla mesai) tablosuna erişim.</summary>
public interface IOvertimeRepository
{
    /// <summary>Verilen aydaki kayıtlar (çalışanıyla birlikte); employeeId verilirse yalnızca onunkiler.</summary>
    Task<List<OvertimeRecord>> GetByMonthAsync(int year, int month, int? employeeId = null);
    Task<OvertimeRecord?> GetByIdAsync(int id);
    Task<OvertimeRecord> InsertAsync(OvertimeRecord record);
    Task<OvertimeRecord> UpdateAsync(OvertimeRecord record);
    Task<bool> DeleteAsync(int id);
}
