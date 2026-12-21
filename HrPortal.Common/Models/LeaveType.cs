namespace HrPortal.Common.Models;

public class LeaveType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool CountsAgainstBalance { get; set; }   // true ise yıllık izin hakkından düşer
}
