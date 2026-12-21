using HrPortal.Common.Models;

namespace HrPortal.DataAccess.Interfaces;

/// <summary>JobTitles tablosuna erişim.</summary>
public interface IJobTitleRepository
{
    Task<List<JobTitle>> GetAllAsync();
    Task<JobTitle?> GetByIdAsync(int id);
    Task<bool> TitleExistsAsync(string title);
    Task<JobTitle> InsertAsync(JobTitle jobTitle);
    Task<JobTitle> UpdateAsync(JobTitle jobTitle);
    Task<bool> DeleteAsync(int id);
}
