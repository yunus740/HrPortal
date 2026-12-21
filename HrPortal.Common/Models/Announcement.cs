namespace HrPortal.Common.Models;

public class Announcement
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public int AuthorId { get; set; }
    public Employee? Author { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
