using HrPortal.Common.Models;

namespace HrPortal.DataAccess.Interfaces;

/// <summary>Announcements tablosuna erişim.</summary>
public interface IAnnouncementRepository
{
    /// <summary>Yazarıyla birlikte, en yeni başta. take verilirse ilk N kayıt.</summary>
    Task<List<Announcement>> GetLatestWithAuthorAsync(int? take = null);
    Task<Announcement?> GetByIdAsync(int id);
    Task<Announcement> InsertAsync(Announcement announcement);
    Task<Announcement> UpdateAsync(Announcement announcement);
    Task<bool> DeleteAsync(int id);
}
