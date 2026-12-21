namespace HrPortal.Common.Models;

// Fazla mesai kaydı. Ücret kayıt anında hesaplanıp saklanır; sonradan maaş değişse de geçmiş ay değişmez.
public class OvertimeRecord
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateTime WorkDate { get; set; }
    public decimal Hours { get; set; }           // ekstra çalışılan saat
    public decimal Multiplier { get; set; }      // 1.5 (hafta içi/cumartesi) veya 2.0 (pazar/resmi tatil)
    public decimal HourlyRate { get; set; }      // kayıt anındaki saatlik ücret (maaş / aylık çalışma saati)
    public decimal Pay { get; set; }             // HourlyRate x Hours x Multiplier
    public string? Note { get; set; }

    public int CreatedById { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
