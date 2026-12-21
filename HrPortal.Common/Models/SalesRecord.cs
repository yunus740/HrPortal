namespace HrPortal.Common.Models;

// Satış kaydı ve ondan doğan satış primi (komisyon).
public class SalesRecord
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateTime SaleDate { get; set; }
    public decimal Amount { get; set; }          // satış tutarı (TL)
    public decimal CommissionRate { get; set; }  // kayıt anındaki prim oranı (0.02 = %2)
    public decimal Commission { get; set; }      // Amount x CommissionRate
    public string? Customer { get; set; }        // müşteri / açıklama

    public int CreatedById { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
