using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using HrPortal.Common.Dtos;

namespace HrPortal.Services.Providers;

// Türkiye resmi tatilleri: https://date.nager.at (anahtar gerektirmez).
// Servise ulaşılamazsa boş liste döner; izin günü yalnızca hafta sonlarına göre hesaplanır.
public class NagerDateHolidayProvider : IHolidayProvider
{
    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly ILogger<NagerDateHolidayProvider> _logger;

    public NagerDateHolidayProvider(HttpClient http, IMemoryCache cache, ILogger<NagerDateHolidayProvider> logger)
    {
        _http = http;
        _cache = cache;
        _logger = logger;
    }

    public async Task<IReadOnlyList<HolidayDto>> GetHolidaysAsync(int year, CancellationToken ct = default)
    {
        var key = $"holidays:{year}";
        if (_cache.TryGetValue(key, out IReadOnlyList<HolidayDto>? cached) && cached != null)
            return cached;

        var list = new List<HolidayDto>();
        var ttl = TimeSpan.FromHours(24);
        try
        {
            using var resp = await _http.GetAsync($"https://date.nager.at/api/v3/PublicHolidays/{year}/TR", ct);
            resp.EnsureSuccessStatusCode();

            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

            // Cevap örneği: [ { "date": "2026-01-01", "localName": "Yılbaşı", ... }, ... ]
            foreach (var item in doc.RootElement.EnumerateArray())
            {
                var date = DateTime.Parse(item.GetProperty("date").GetString()!, CultureInfo.InvariantCulture);
                var name = item.TryGetProperty("localName", out var ln) ? ln.GetString() ?? "" : "";
                list.Add(new HolidayDto(date.Date, name));
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "{Year} resmi tatilleri alınamadı", year);
            ttl = TimeSpan.FromMinutes(5); // başarısız sonucu kısa süre sakla, sonra tekrar dene
        }

        _cache.Set(key, (IReadOnlyList<HolidayDto>)list, ttl);
        return list;
    }
}
