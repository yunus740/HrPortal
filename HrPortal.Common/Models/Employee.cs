namespace HrPortal.Common.Models;

// Hem çalışan kaydı hem de giriş hesabıdır (kütüphane projesindeki USERS tablosunun karşılığı).
public class Employee
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = Roles.Employee;
    public bool IsActive { get; set; } = true;
    public string? Phone { get; set; }

    public int DepartmentId { get; set; }
    public Department? Department { get; set; }
    public int JobTitleId { get; set; }
    public JobTitle? JobTitle { get; set; }

    public DateTime HireDate { get; set; } = DateTime.Today;
    public decimal Salary { get; set; }
    public int AnnualLeaveDays { get; set; } = 14;   // yıllık izin hakkı (gün)
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
