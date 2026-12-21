using Microsoft.EntityFrameworkCore;
using HrPortal.Common.Models;
using HrPortal.Data;
using HrPortal.DataAccess.Interfaces;

namespace HrPortal.DataAccess.Concrete;

public class JobTitleRepository : IJobTitleRepository
{
    private readonly AppDbContext _context;
    public JobTitleRepository(AppDbContext context) => _context = context;

    public Task<List<JobTitle>> GetAllAsync() =>
        _context.JobTitles.AsNoTracking().OrderBy(t => t.Title).ToListAsync();

    public async Task<JobTitle?> GetByIdAsync(int id) => await _context.JobTitles.FindAsync(id);

    public Task<bool> TitleExistsAsync(string title) =>
        _context.JobTitles.AnyAsync(t => t.Title == title);

    public async Task<JobTitle> InsertAsync(JobTitle jobTitle)
    {
        await _context.JobTitles.AddAsync(jobTitle);
        await _context.SaveChangesAsync();
        return jobTitle;
    }

    public async Task<JobTitle> UpdateAsync(JobTitle jobTitle)
    {
        _context.JobTitles.Update(jobTitle);
        await _context.SaveChangesAsync();
        return jobTitle;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _context.JobTitles.FindAsync(id);
        if (entity == null) return false;
        _context.JobTitles.Remove(entity);
        await _context.SaveChangesAsync();
        return true;
    }
}
