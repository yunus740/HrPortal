namespace HrPortal.Services;

public static class LeaveCalculator
{
    /// <summary>Başlangıç ve bitiş dahil, hafta sonu ve resmi tatiller hariç iş günü sayısı.</summary>
    public static int CountWorkingDays(DateTime start, DateTime end, ISet<DateTime> holidays)
    {
        int count = 0;
        for (var d = start.Date; d <= end.Date; d = d.AddDays(1))
        {
            if (d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday) continue;
            if (holidays.Contains(d)) continue;
            count++;
        }
        return count;
    }
}
