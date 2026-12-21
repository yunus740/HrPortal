using HrPortal.Common.Dtos;

namespace HrPortal.Services.Providers;

/// <summary>Resmi tatil bilgisini veren web servis soyutlaması (izin günü hesabında kullanılır).</summary>
public interface IHolidayProvider
{
    Task<IReadOnlyList<HolidayDto>> GetHolidaysAsync(int year, CancellationToken ct = default);
}
