using HrPortal.Common.Models;

namespace HrPortal.DataAccess.Interfaces;

/// <summary>Departments tablosuna erişim.</summary>
public interface IDepartmentRepository
{
    Task<List<Department>> GetAllAsync();
    Task<Department?> GetByIdAsync(int id);
    Task<bool> NameExistsAsync(string name, int? exceptId = null);
    Task<Department> InsertAsync(Department department);
    Task<Department> UpdateAsync(Department department);
    Task<bool> DeleteAsync(int id);
}
