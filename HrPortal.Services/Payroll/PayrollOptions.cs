namespace HrPortal.Services.Payroll;

/// <summary>appsettings.json içindeki "Payroll" bölümü. Oranları kodu değiştirmeden buradan ayarlayabilirsiniz.</summary>
public class PayrollOptions
{
    /// <summary>Aylık çalışma saati (saatlik ücret = maaş / bu değer). 30 gün x 7,5 saat = 225.</summary>
    public decimal MonthlyWorkHours { get; set; } = 225m;

    /// <summary>Hafta içi ve cumartesi fazla mesai çarpanı.</summary>
    public decimal OvertimeMultiplier { get; set; } = 1.5m;

    /// <summary>Pazar ve resmi tatil fazla mesai çarpanı.</summary>
    public decimal HolidayOvertimeMultiplier { get; set; } = 2.0m;

    /// <summary>Satış primi oranı (0.02 = satış tutarının %2'si).</summary>
    public decimal SalesCommissionRate { get; set; } = 0.02m;

    /// <summary>Bir çalışan için bir günde girilebilecek en fazla fazla mesai saati (makul üst sınır).</summary>
    public decimal MaxOvertimeHoursPerDay { get; set; } = 12m;
}
