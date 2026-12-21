namespace HrPortal.Common.Models;

// Önemli bir görevin tamamlanması karşılığında verilen sabit tutarlı prim.
public class TaskBonus
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public string Title { get; set; } = string.Empty;   // görev adı
    public DateTime CompletedDate { get; set; }
    public decimal Amount { get; set; }                 // prim tutarı (TL)
    public string? Note { get; set; }

    public int CreatedById { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
