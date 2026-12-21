using HrPortal.Common.Models;

namespace HrPortal.DataAccess.Interfaces;

/// <summary>SalesRecords (satış) tablosuna erişim.</summary>
public interface ISalesRepository
{
    Task<List<SalesRecord>> GetByMonthAsync(int year, int month, int? employeeId = null);
    Task<SalesRecord?> GetByIdAsync(int id);
    Task<SalesRecord> InsertAsync(SalesRecord record);
    Task<SalesRecord> UpdateAsync(SalesRecord record);
    Task<bool> DeleteAsync(int id);
}
