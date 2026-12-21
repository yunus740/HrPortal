namespace HrPortal.Services.Payroll;

/// <summary>Ek ödeme formülleri (saf fonksiyonlar; veritabanına dokunmaz).</summary>
public static class PayrollCalculator
{
    /// <summary>Saatlik ücret = aylık maaş / aylık çalışma saati.</summary>
    public static decimal HourlyRate(decimal monthlySalary, decimal monthlyWorkHours) =>
        monthlyWorkHours <= 0 ? 0 : Math.Round(monthlySalary / monthlyWorkHours, 2);

    /// <summary>Fazla mesai ücreti = saatlik ücret x saat x çarpan.</summary>
    public static decimal OvertimePay(decimal hourlyRate, decimal hours, decimal multiplier) =>
        Math.Round(hourlyRate * hours * multiplier, 2);

    /// <summary>Satış primi = satış tutarı x prim oranı.</summary>
    public static decimal Commission(decimal saleAmount, decimal rate) =>
        Math.Round(saleAmount * rate, 2);
}
