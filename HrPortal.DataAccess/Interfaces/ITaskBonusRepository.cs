using HrPortal.Common.Models;

namespace HrPortal.DataAccess.Interfaces;

/// <summary>TaskBonuses (önemli görev primi) tablosuna erişim.</summary>
public interface ITaskBonusRepository
{
    Task<List<TaskBonus>> GetByMonthAsync(int year, int month, int? employeeId = null);
    Task<TaskBonus?> GetByIdAsync(int id);
    Task<TaskBonus> InsertAsync(TaskBonus record);
    Task<TaskBonus> UpdateAsync(TaskBonus record);
    Task<bool> DeleteAsync(int id);
}
