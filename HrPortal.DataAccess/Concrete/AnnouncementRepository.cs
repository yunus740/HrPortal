using Microsoft.EntityFrameworkCore;
using HrPortal.Common.Models;
using HrPortal.Data;
using HrPortal.DataAccess.Interfaces;

namespace HrPortal.DataAccess.Concrete;

public class AnnouncementRepository : IAnnouncementRepository
{
    private readonly AppDbContext _context;
    public AnnouncementRepository(AppDbContext context) => _context = context;

    public async Task<List<Announcement>> GetLatestWithAuthorAsync(int? take = null)
    {
        var query = _context.Announcements.AsNoTracking().Include(a => a.Author)
            .OrderByDescending(a => a.CreatedAt).AsQueryable();
        if (take.HasValue) query = query.Take(take.Value);
        return await query.ToListAsync();
    }

    public async Task<Announcement?> GetByIdAsync(int id) => await _context.Announcements.FindAsync(id);

    public async Task<Announcement> InsertAsync(Announcement announcement)
    {
        await _context.Announcements.AddAsync(announcement);
        await _context.SaveChangesAsync();
        return announcement;
    }

    public async Task<Announcement> UpdateAsync(Announcement announcement)
    {
        _context.Announcements.Update(announcement);
        await _context.SaveChangesAsync();
        return announcement;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _context.Announcements.FindAsync(id);
        if (entity == null) return false;
        _context.Announcements.Remove(entity);
        await _context.SaveChangesAsync();
        return true;
    }
}
