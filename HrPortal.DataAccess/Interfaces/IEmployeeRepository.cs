using HrPortal.Common.Models;

namespace HrPortal.DataAccess.Interfaces;

/// <summary>Çalışanla birlikte silinen kayıtların sayıları (log için).</summary>
public record DeletedEmployeeRecords(int Leaves, int Overtime, int Sales, int TaskBonuses, int Announcements);

/// <summary>Employees tablosuna erişim.</summary>
public interface IEmployeeRepository
{
    /// <summary>Departman ve ünvanıyla birlikte, ada göre sıralı (takipsiz).</summary>
    Task<List<Employee>> GetAllWithDetailsAsync(bool onlyActive = false, int? departmentId = null);
    /// <summary>Takipli kayıt (güncelleme için).</summary>
    Task<Employee?> GetByIdAsync(int id);
    Task<Employee?> GetByIdWithDetailsAsync(int id);
    Task<Employee?> GetByEmailWithDetailsAsync(string email);
    Task<bool> EmailExistsAsync(string email, int? exceptId = null);
    Task<Dictionary<int, string>> GetNamesAsync(IEnumerable<int> ids);
    Task<Dictionary<int, int>> GetActiveCountsByDepartmentAsync();
    Task<bool> AnyInDepartmentAsync(int departmentId);
    Task<bool> AnyWithJobTitleAsync(int jobTitleId);
    Task<Employee> InsertAsync(Employee employee);
    Task<Employee> UpdateAsync(Employee employee);
    /// <summary>Çalışanı ve ona bağlı tüm kayıtları kalıcı olarak siler. Çalışan yoksa null döner.</summary>
    Task<DeletedEmployeeRecords?> DeleteWithRecordsAsync(int id);
}
